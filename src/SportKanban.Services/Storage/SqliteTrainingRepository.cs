using System.Globalization;
using System.IO;
using Microsoft.Data.Sqlite;
using SportKanban.Core.Contracts;
using SportKanban.Core.Infrastructure;
using SportKanban.Core.Models;

namespace SportKanban.Services.Storage;

/// <summary>Хранит один план тренировок в базе данных SQLite.</summary>
public sealed class SqliteTrainingRepository : ITrainingRepository
{
    private const int ApplicationId = 0x534B414E;
    private const int SchemaVersion = 1;

    private readonly IAppLogger _logger;
    private readonly string _defaultPath;
    private readonly string _legacyJsonPath;

    public SqliteTrainingRepository(IAppLogger logger)
        : this(logger, AppDataPaths.DatabaseFile, AppDataPaths.TrainingsFile)
    {
    }

    public SqliteTrainingRepository(IAppLogger logger, string storagePath, string legacyJsonPath = null)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _defaultPath = Path.GetFullPath(storagePath);
        _legacyJsonPath = legacyJsonPath;
        StoragePath = _defaultPath;
    }

    public string StoragePath { get; set; }
    public bool Exists => File.Exists(StoragePath);

    public TrainingStorageResult Load()
    {
        var isDefaultPlan = string.Equals(StoragePath, _defaultPath, StringComparison.OrdinalIgnoreCase);
        try
        {
            using var connection = OpenConnection(isDefaultPlan ? SqliteOpenMode.ReadWriteCreate : SqliteOpenMode.ReadWrite);
            using var transaction = connection.BeginTransaction();
            string warning = null;

            if (EnsureSchema(transaction, canCreate: isDefaultPlan))
            {
                warning = ImportLegacyPlan(transaction);
            }

            using var command = CreateCommand(transaction, """
                SELECT id, title, description, sport, intensity, priority, status, scheduled_date,
                       start_time_ticks, duration_minutes, sets, reps, weight_kg, notes,
                       created_at, updated_at, completed_at, position
                FROM trainings
                ORDER BY status, position;
                """);
            var trainings = new List<Training>();
            using (var reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    trainings.Add(ReadTraining(reader));
                }
            }

            transaction.Commit();
            return new TrainingStorageResult { Trainings = trainings, Warning = warning };
        }
        catch (Exception exception) when (IsStorageFailure(exception))
        {
            _logger.Error($"Не удалось загрузить базу данных: {StoragePath}.", exception);
            var message = exception is InvalidDataException ? exception.Message : AppMessages.LoadFailed(StoragePath);
            throw new TrainingStorageException(message, StoragePath, exception);
        }
    }

    public void Save(IReadOnlyCollection<Training> trainings)
    {
        ArgumentNullException.ThrowIfNull(trainings);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(StoragePath)));
            using var connection = OpenConnection(SqliteOpenMode.ReadWriteCreate);
            using var transaction = connection.BeginTransaction();
            EnsureSchema(transaction, canCreate: true);

            using var clear = CreateCommand(transaction, "DELETE FROM trainings;");
            clear.ExecuteNonQuery();
            WriteTrainings(transaction, trainings);
            transaction.Commit();
        }
        catch (Exception exception) when (IsStorageFailure(exception))
        {
            _logger.Error($"Не удалось сохранить базу данных: {StoragePath}.", exception);
            var message = exception is InvalidDataException
                ? exception.Message
                : $"Не удалось сохранить данные в базу {StoragePath}.";
            throw new TrainingStorageException(message, StoragePath, exception);
        }
    }

    private string ImportLegacyPlan(SqliteTransaction transaction)
    {
        if (_legacyJsonPath == null)
        {
            return AppMessages.FirstRunInfo;
        }

        var source = new JsonTrainingRepository(_logger, _legacyJsonPath);
        if (!source.Exists && !File.Exists(source.BackupPath))
        {
            return AppMessages.FirstRunInfo;
        }

        var result = source.LoadForImport(allowMissingMainFile: true);
        WriteTrainings(transaction, result.Trainings);
        var message = $"Из прежнего JSON-плана перенесено тренировок: {result.Trainings.Count}.";
        return result.UsedBackup ? $"{message} {result.Warning}" : message;
    }

    private SqliteConnection OpenConnection(SqliteOpenMode mode)
    {
        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = StoragePath,
            Mode = mode,
            Pooling = false,
            DefaultTimeout = 5
        };
        var connection = new SqliteConnection(connectionString.ToString());
        try
        {
            connection.Open();
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    private static bool EnsureSchema(SqliteTransaction transaction, bool canCreate)
    {
        using var versionCommand = CreateCommand(transaction, "PRAGMA user_version;");
        using var idCommand = CreateCommand(transaction, "PRAGMA application_id;");
        var version = (long)versionCommand.ExecuteScalar();
        var applicationId = (long)idCommand.ExecuteScalar();
        if (applicationId == ApplicationId && version == SchemaVersion)
        {
            return false;
        }

        if (applicationId == ApplicationId)
        {
            throw new InvalidDataException($"Эта версия SportKanban не поддерживает схему базы данных {version}.");
        }

        using var objects = CreateCommand(transaction, "SELECT COUNT(*) FROM sqlite_schema;");
        if (!canCreate || applicationId != 0 || version != 0 || (long)objects.ExecuteScalar() != 0)
        {
            throw new InvalidDataException("Выбранный файл не является базой данных SportKanban.");
        }

        using var create = CreateCommand(transaction, $"""
            CREATE TABLE trainings (
                id TEXT NOT NULL PRIMARY KEY,
                title TEXT NOT NULL,
                description TEXT,
                sport INTEGER NOT NULL,
                intensity INTEGER NOT NULL,
                priority INTEGER NOT NULL,
                status INTEGER NOT NULL,
                scheduled_date TEXT,
                start_time_ticks INTEGER,
                duration_minutes INTEGER NOT NULL,
                sets INTEGER,
                reps INTEGER,
                weight_kg REAL,
                notes TEXT,
                created_at TEXT NOT NULL,
                updated_at TEXT NOT NULL,
                completed_at TEXT,
                position INTEGER NOT NULL
            );
            CREATE INDEX trainings_by_status_position ON trainings(status, position);
            PRAGMA application_id = {ApplicationId};
            PRAGMA user_version = {SchemaVersion};
            """);
        create.ExecuteNonQuery();
        return true;
    }

    private static Training ReadTraining(SqliteDataReader reader) => new()
    {
        Id = reader.GetGuid(0),
        Title = reader.GetString(1),
        Description = reader.IsDBNull(2) ? null : reader.GetString(2),
        Sport = (SportKind)reader.GetInt32(3),
        Intensity = (TrainingIntensity)reader.GetInt32(4),
        Priority = (TrainingPriority)reader.GetInt32(5),
        Status = (TrainingStatus)reader.GetInt32(6),
        ScheduledDate = reader.IsDBNull(7) ? null : ParseDate(reader.GetString(7)),
        StartTime = reader.IsDBNull(8) ? null : TimeSpan.FromTicks(reader.GetInt64(8)),
        DurationMinutes = reader.GetInt32(9),
        Sets = reader.IsDBNull(10) ? null : reader.GetInt32(10),
        Reps = reader.IsDBNull(11) ? null : reader.GetInt32(11),
        WeightKg = reader.IsDBNull(12) ? null : reader.GetDouble(12),
        Notes = reader.IsDBNull(13) ? null : reader.GetString(13),
        CreatedAt = ParseDate(reader.GetString(14)),
        UpdatedAt = ParseDate(reader.GetString(15)),
        CompletedAt = reader.IsDBNull(16) ? null : ParseDate(reader.GetString(16)),
        Order = reader.GetInt32(17)
    };

    private static void WriteTrainings(SqliteTransaction transaction, IReadOnlyCollection<Training> trainings)
    {
        using var command = CreateCommand(transaction, """
            INSERT INTO trainings (id, title, description, sport, intensity, priority, status,
                scheduled_date, start_time_ticks, duration_minutes, sets, reps, weight_kg, notes,
                created_at, updated_at, completed_at, position)
            VALUES ($id, $title, $description, $sport, $intensity, $priority, $status,
                $scheduledDate, $startTimeTicks, $durationMinutes, $sets, $reps, $weightKg, $notes,
                $createdAt, $updatedAt, $completedAt, $position);
            """);

        foreach (var training in trainings)
        {
            command.Parameters.Clear();
            command.Parameters.AddWithValue("$id", training.Id);
            command.Parameters.AddWithValue("$title", training.Title);
            AddOptional(command, "$description", training.Description);
            command.Parameters.AddWithValue("$sport", (int)training.Sport);
            command.Parameters.AddWithValue("$intensity", (int)training.Intensity);
            command.Parameters.AddWithValue("$priority", (int)training.Priority);
            command.Parameters.AddWithValue("$status", (int)training.Status);
            AddOptional(command, "$scheduledDate", training.ScheduledDate?.ToString("O", CultureInfo.InvariantCulture));
            AddOptional(command, "$startTimeTicks", training.StartTime?.Ticks);
            command.Parameters.AddWithValue("$durationMinutes", training.DurationMinutes);
            AddOptional(command, "$sets", training.Sets);
            AddOptional(command, "$reps", training.Reps);
            AddOptional(command, "$weightKg", training.WeightKg);
            AddOptional(command, "$notes", training.Notes);
            command.Parameters.AddWithValue("$createdAt", training.CreatedAt.ToString("O", CultureInfo.InvariantCulture));
            command.Parameters.AddWithValue("$updatedAt", training.UpdatedAt.ToString("O", CultureInfo.InvariantCulture));
            AddOptional(command, "$completedAt", training.CompletedAt?.ToString("O", CultureInfo.InvariantCulture));
            command.Parameters.AddWithValue("$position", training.Order);
            command.ExecuteNonQuery();
        }
    }

    private static void AddOptional(SqliteCommand command, string name, object value) =>
        command.Parameters.AddWithValue(name, value ?? DBNull.Value);

    private static DateTime ParseDate(string value) =>
        DateTime.ParseExact(value, "O", CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);

    private static SqliteCommand CreateCommand(SqliteTransaction transaction, string sql)
    {
        var command = transaction.Connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        return command;
    }

    private static bool IsStorageFailure(Exception exception) =>
        exception is SqliteException or IOException or InvalidDataException or UnauthorizedAccessException or
            FormatException or InvalidCastException;
}
