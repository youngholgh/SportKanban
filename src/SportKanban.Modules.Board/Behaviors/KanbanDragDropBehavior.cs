using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using SportKanban.Modules.Board.Contracts;
using SportKanban.Modules.Board.ViewModels;

namespace SportKanban.Modules.Board.Behaviors;

/// <summary>
/// Присоединяемое поведение, реализующее перетаскивание карточек тренировок
/// между колонками канбан-доски. Механика мыши полностью находится в поведении,
/// а решение о переносе данных принимает модель представления колонки,
/// поэтому в code-behind представления кода нет.
/// </summary>
public static class KanbanDragDropBehavior
{
    /// <summary>Идентификатор формата данных, который переносится при перетаскивании.</summary>
    public const string CardDataFormat = "SportKanban.TrainingCard";

    /// <summary>Состояние перетаскивания для конкретного списка карточек.</summary>
    private sealed class DragState
    {
        public Point StartPoint { get; set; }

        public TrainingCardViewModel Card { get; set; }

        public bool IsDragging { get; set; }
    }

    /// <summary>Свойство, включающее поведение у списка карточек.</summary>
    public static readonly DependencyProperty IsEnabledProperty =
        DependencyProperty.RegisterAttached(
            "IsEnabled",
            typeof(bool),
            typeof(KanbanDragDropBehavior),
            new PropertyMetadata(false, OnIsEnabledChanged));

    private static readonly DependencyProperty DragStateProperty =
        DependencyProperty.RegisterAttached(
            "DragState",
            typeof(DragState),
            typeof(KanbanDragDropBehavior),
            new PropertyMetadata(null));

    /// <summary>Включает или отключает поведение.</summary>
    public static void SetIsEnabled(DependencyObject element, bool value) =>
        element.SetValue(IsEnabledProperty, value);

    /// <summary>Возвращает признак включённого поведения.</summary>
    public static bool GetIsEnabled(DependencyObject element) =>
        (bool)element.GetValue(IsEnabledProperty);

    private static void OnIsEnabledChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs args)
    {
        if (dependencyObject is not ListBox listBox)
        {
            return;
        }

        if (args.NewValue is true)
        {
            listBox.AllowDrop = true;
            listBox.PreviewMouseLeftButtonDown += OnPreviewMouseLeftButtonDown;
            listBox.PreviewMouseLeftButtonUp += OnPreviewMouseLeftButtonUp;
            listBox.PreviewMouseMove += OnPreviewMouseMove;
            listBox.DragOver += OnDragOver;
            listBox.Drop += OnDrop;
        }
        else
        {
            listBox.PreviewMouseLeftButtonDown -= OnPreviewMouseLeftButtonDown;
            listBox.PreviewMouseLeftButtonUp -= OnPreviewMouseLeftButtonUp;
            listBox.PreviewMouseMove -= OnPreviewMouseMove;
            listBox.DragOver -= OnDragOver;
            listBox.Drop -= OnDrop;
        }
    }

    private static DragState GetState(ListBox listBox)
    {
        if (listBox.GetValue(DragStateProperty) is DragState state)
        {
            return state;
        }

        state = new DragState();
        listBox.SetValue(DragStateProperty, state);
        return state;
    }

    private static void OnPreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        var listBox = (ListBox)sender;
        var state = GetState(listBox);
        state.Card = null;
        state.IsDragging = false;

        if (IsInteractiveElement(e.OriginalSource as DependencyObject))
        {
            // Нажатие на кнопку карточки не должно начинать перетаскивание.
            return;
        }

        var container = FindAncestor<ListBoxItem>(e.OriginalSource as DependencyObject);
        if (container?.DataContext is not TrainingCardViewModel card)
        {
            return;
        }

        state.StartPoint = e.GetPosition(listBox);
        state.Card = card;
    }

    private static void OnPreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        var state = GetState((ListBox)sender);
        state.Card = null;
        state.IsDragging = false;
    }

    private static void OnPreviewMouseMove(object sender, MouseEventArgs e)
    {
        var listBox = (ListBox)sender;
        var state = GetState(listBox);

        if (state.Card == null || state.IsDragging)
        {
            return;
        }

        if (e.LeftButton != MouseButtonState.Pressed)
        {
            state.Card = null;
            return;
        }

        var position = e.GetPosition(listBox);
        var offsetX = Math.Abs(position.X - state.StartPoint.X);
        var offsetY = Math.Abs(position.Y - state.StartPoint.Y);
        if (offsetX < SystemParameters.MinimumHorizontalDragDistance &&
            offsetY < SystemParameters.MinimumVerticalDragDistance)
        {
            return;
        }

        var card = state.Card;
        state.Card = null;
        state.IsDragging = true;

        try
        {
            var data = new DataObject(CardDataFormat, card);
            DragDrop.DoDragDrop(listBox, data, DragDropEffects.Move);
        }
        finally
        {
            state.IsDragging = false;
        }
    }

    private static void OnDragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(CardDataFormat)
            ? DragDropEffects.Move
            : DragDropEffects.None;
        e.Handled = true;
    }

    private static void OnDrop(object sender, DragEventArgs e)
    {
        if (sender is not ListBox listBox)
        {
            return;
        }

        if (e.Data.GetData(CardDataFormat) is not TrainingCardViewModel card)
        {
            return;
        }

        if (listBox.DataContext is not ICardDropTarget target)
        {
            return;
        }

        var insertIndex = CalculateInsertIndex(listBox, e.GetPosition(listBox));
        target.AcceptCard(card, insertIndex);
        e.Handled = true;
    }

    private static int CalculateInsertIndex(ListBox listBox, Point dropPoint)
    {
        for (var index = 0; index < listBox.Items.Count; index++)
        {
            if (listBox.ItemContainerGenerator.ContainerFromIndex(index) is not ListBoxItem container)
            {
                continue;
            }

            var position = container.TransformToAncestor(listBox).Transform(new Point(0, 0));
            if (dropPoint.Y < position.Y + container.ActualHeight / 2)
            {
                return index;
            }
        }

        return listBox.Items.Count;
    }

    private static bool IsInteractiveElement(DependencyObject source) =>
        FindAncestor<ButtonBase>(source) != null;

    private static T FindAncestor<T>(DependencyObject source) where T : DependencyObject
    {
        var current = source;
        while (current != null && current is not T)
        {
            current = current is Visual
                ? VisualTreeHelper.GetParent(current)
                : LogicalTreeHelper.GetParent(current);
        }

        return current as T;
    }
}
