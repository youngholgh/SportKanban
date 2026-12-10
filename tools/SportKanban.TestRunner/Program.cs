using System.IO;
using System.Reflection;
using System.Text;
using Xunit;

namespace SportKanban.TestRunner;

/// <summary>
/// Консольный запуск модульных проверок. Находит в сборке тестов методы,
/// помеченные атрибутами xUnit, выполняет их и выводит протокол проверки.
/// Программа не заменяет среду тестирования, но позволяет выполнить те же
/// проверки на компьютере без установленного хоста VSTest.
/// </summary>
public static class Program
{
    private static int _passed;
    private static int _failed;
    private static readonly List<string> Failures = new();

    /// <summary>Точка входа.</summary>
    public static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        var testAssembly = typeof(Tests.TrainingValidatorTests).Assembly;
        var outputPath = args.Length > 0 ? args[0] : null;
        var report = new StringBuilder();

        Write(report, "ПРОТОКОЛ АВТОМАТИЧЕСКОЙ ПРОВЕРКИ БИЗНЕС-ЛОГИКИ");
        Write(report, "Сборка проверок: " + testAssembly.GetName().Name);
        Write(report, "Дата и время: " + DateTime.Now.ToString("dd.MM.yyyy HH:mm"));
        Write(report, string.Empty);

        var number = 0;
        foreach (var type in GetTestClasses(testAssembly))
        {
            foreach (var method in GetTestMethods(type))
            {
                var theoryData = method.GetCustomAttributes<InlineDataAttribute>(false).ToList();
                if (theoryData.Count > 0)
                {
                    foreach (var attribute in theoryData)
                    {
                        foreach (var row in attribute.GetData(method))
                        {
                            number++;
                            Execute(report, number, type, method, row);
                        }
                    }
                }
                else
                {
                    number++;
                    Execute(report, number, type, method, Array.Empty<object>());
                }
            }
        }

        Write(report, string.Empty);
        Write(report, $"Всего проверок: {_passed + _failed}. Успешно: {_passed}. С ошибкой: {_failed}.");

        if (_failed > 0)
        {
            Write(report, string.Empty);
            Write(report, "Описание ошибок:");
            foreach (var failure in Failures)
            {
                Write(report, "  " + failure);
            }
        }

        var text = report.ToString();
        Console.WriteLine(text);

        if (!string.IsNullOrWhiteSpace(outputPath))
        {
            var directory = Path.GetDirectoryName(Path.GetFullPath(outputPath));
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(outputPath, text, Encoding.UTF8);
        }

        return _failed == 0 ? 0 : 1;
    }

    private static IEnumerable<Type> GetTestClasses(Assembly assembly) =>
        assembly.GetTypes()
            .Where(type => type.IsClass && !type.IsAbstract && type.Namespace == "SportKanban.Tests")
            .OrderBy(type => type.Name);

    private static IEnumerable<MethodInfo> GetTestMethods(Type type) =>
        type.GetMethods(BindingFlags.Public | BindingFlags.Instance)
            .Where(method => method.GetCustomAttributes<FactAttribute>(false).Any())
            .OrderBy(method => method.Name);

    private static void Execute(
        StringBuilder report,
        int number,
        Type type,
        MethodInfo method,
        object[] arguments)
    {
        var caption = type.Name + "." + method.Name;
        if (arguments.Length > 0)
        {
            caption += "(" + string.Join(", ", arguments.Select(FormatArgument)) + ")";
        }

        object instance = null;
        try
        {
            instance = Activator.CreateInstance(type);
            method.Invoke(instance, arguments);
            _passed++;
            Write(report, $"{number:00}. ВЫПОЛНЕНО  {caption}");
        }
        catch (TargetInvocationException exception)
        {
            _failed++;
            var inner = exception.InnerException ?? exception;
            Failures.Add(caption + " — " + inner.GetType().Name + ": " + inner.Message);
            Write(report, $"{number:00}. ОШИБКА    {caption}");
            Write(report, "     " + inner.GetType().Name + ": " + inner.Message);
        }
        catch (Exception exception)
        {
            _failed++;
            Failures.Add(caption + " — " + exception.GetType().Name + ": " + exception.Message);
            Write(report, $"{number:00}. ОШИБКА    {caption}");
            Write(report, "     " + exception.Message);
        }
        finally
        {
            if (instance is IDisposable disposable)
            {
                try
                {
                    disposable.Dispose();
                }
                catch (Exception exception)
                {
                    Write(report, "     Предупреждение при освобождении ресурсов: " + exception.Message);
                }
            }
        }
    }

    private static string FormatArgument(object argument) => argument switch
    {
        null => "null",
        string text => "\"" + text + "\"",
        _ => argument.ToString()
    };

    private static void Write(StringBuilder report, string line)
    {
        report.AppendLine(line);
    }
}
