using System.Collections.ObjectModel;
using System.Windows.Input;
using Prism.Commands;
using Prism.Mvvm;
using SportKanban.Core.Infrastructure;
using SportKanban.Core.Models;
using SportKanban.Modules.Board.Contracts;

namespace SportKanban.Modules.Board.ViewModels;

/// <summary>
/// Модель представления одной колонки канбан-доски.
/// Колонка хранит карточки своей стадии и принимает перетаскиваемые карточки
/// через контракт <see cref="ICardDropTarget"/>.
/// </summary>
public sealed class BoardColumnViewModel : BindableBase, ICardDropTarget
{
    private readonly Action<TrainingStatus> _addRequested;
    private readonly Action<TrainingCardViewModel, TrainingStatus, int> _dropRequested;

    /// <summary>Создание колонки доски.</summary>
    public BoardColumnViewModel(
        TrainingStatus status,
        string title,
        string emptyHint,
        Action<TrainingStatus> addRequested,
        Action<TrainingCardViewModel, TrainingStatus, int> dropRequested)
    {
        Status = status;
        Title = title;
        EmptyHint = emptyHint;
        _addRequested = addRequested ?? throw new ArgumentNullException(nameof(addRequested));
        _dropRequested = dropRequested ?? throw new ArgumentNullException(nameof(dropRequested));

        AddCommand = new DelegateCommand(() => _addRequested(Status));
    }

    /// <summary>Стадия тренировочного процесса, которой соответствует колонка.</summary>
    public TrainingStatus Status { get; }

    /// <summary>Название колонки.</summary>
    public string Title { get; }

    /// <summary>Подсказка, отображаемая в пустой колонке.</summary>
    public string EmptyHint { get; }

    /// <summary>Карточки тренировок колонки.</summary>
    public ObservableCollection<TrainingCardViewModel> Items { get; } = new();

    /// <summary>Количество карточек в колонке.</summary>
    public int Count => Items.Count;

    /// <summary>Количество карточек в виде текста для заголовка колонки.</summary>
    public string CountText => Items.Count.ToString();

    /// <summary>Признак пустой колонки.</summary>
    public bool IsEmpty => Items.Count == 0;

    /// <summary>Команда создания тренировки в этой колонке.</summary>
    public ICommand AddCommand { get; }

    /// <summary>Полностью заменяет содержимое колонки.</summary>
    public void ReplaceItems(IEnumerable<TrainingCardViewModel> cards)
    {
        Items.Clear();
        foreach (var card in cards)
        {
            Items.Add(card);
        }

        RaisePropertyChanged(nameof(Count));
        RaisePropertyChanged(nameof(CountText));
        RaisePropertyChanged(nameof(IsEmpty));
    }

    /// <inheritdoc />
    public void AcceptCard(TrainingCardViewModel card, int insertIndex)
    {
        if (card == null)
        {
            return;
        }

        _dropRequested(card, Status, insertIndex);
    }

    /// <summary>Название колонки по её стадии.</summary>
    public static string TitleOf(TrainingStatus status) => TrainingLookups.TitleOf(status);
}
