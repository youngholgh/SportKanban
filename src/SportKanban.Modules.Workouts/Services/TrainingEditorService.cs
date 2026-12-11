using System.Windows;
using SportKanban.Core.Contracts;
using SportKanban.Core.Infrastructure;
using SportKanban.Core.Models;
using SportKanban.Modules.Workouts.ViewModels;
using SportKanban.Modules.Workouts.Views;

namespace SportKanban.Modules.Workouts.Services;

/// <summary>
/// Реализация сервиса диалоговых окон тренировки.
/// Модуль «Доска» работает только с интерфейсом <see cref="ITrainingEditorService"/>
/// из ядра, а конкретное окно создаётся здесь, поэтому связность модулей
/// остаётся низкой, а зависимости передаются через контейнер.
/// </summary>
public sealed class TrainingEditorService : ITrainingEditorService
{
    private readonly ITrainingValidator _validator;
    private readonly IAppLogger _logger;

    /// <summary>Создание сервиса с внедрением проверки данных и журнала.</summary>
    public TrainingEditorService(ITrainingValidator validator, IAppLogger logger)
    {
        _validator = validator ?? throw new ArgumentNullException(nameof(validator));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public Training Create(TrainingStatus status)
    {
        _logger.Info("Открытие окна создания тренировки.");
        var template = new Training
        {
            Status = status,
            DurationMinutes = 60,
            ScheduledDate = status == TrainingStatus.Backlog ? null : DateTime.Today
        };

        var viewModel = new TrainingEditorViewModel(_validator, template, isNew: true);
        return ShowEditor(viewModel);
    }

    /// <inheritdoc />
    public Training CreateFrom(Training training)
    {
        ArgumentNullException.ThrowIfNull(training);

        var template = training.Copy();
        template.Id = Guid.Empty;
        template.Status = TrainingStatus.Backlog;
        template.ScheduledDate = null;
        template.StartTime = null;
        template.CompletedAt = null;

        var viewModel = new TrainingEditorViewModel(_validator, template, isNew: true);
        return ShowEditor(viewModel);
    }

    /// <inheritdoc />
    public Training Edit(Training training)
    {
        if (training == null)
        {
            throw new ArgumentNullException(nameof(training));
        }

        var viewModel = new TrainingEditorViewModel(_validator, training.Copy(), isNew: false);
        return ShowEditor(viewModel);
    }

    /// <inheritdoc />
    public void ShowDetails(Training training)
    {
        if (training == null)
        {
            throw new ArgumentNullException(nameof(training));
        }

        var viewModel = new TrainingDetailsViewModel(training.Copy());
        var window = new TrainingDetailsWindow
        {
            DataContext = viewModel,
            Owner = Application.Current?.MainWindow
        };

        viewModel.CloseRequested += (sender, args) =>
        {
            window.DialogResult = true;
            window.Close();
        };

        window.ShowDialog();
    }

    private static Training ShowEditor(TrainingEditorViewModel viewModel)
    {
        var window = new TrainingEditorWindow
        {
            DataContext = viewModel,
            Owner = Application.Current?.MainWindow
        };

        EventHandler<bool> handler = null;
        handler = (sender, save) =>
        {
            viewModel.CloseRequested -= handler;
            window.DialogResult = save;
        };

        viewModel.CloseRequested += handler;
        var dialogResult = window.ShowDialog();
        return dialogResult == true ? viewModel.Result : null;
    }
}
