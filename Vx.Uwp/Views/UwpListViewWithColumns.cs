using Microsoft.UI.Xaml.Controls;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Diagnostics;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using ToolsPortable;
using Vx.Views;
using Windows.Foundation;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Hosting;

namespace Vx.Uwp.Views
{
    public partial class UwpListViewWithColumns : UwpView<Vx.Views.ListViewWithColumns, ScrollViewer>
    {
        private readonly ItemsRepeater _itemsRepeater;
        private readonly GroupedLayout _groupedLayout = new GroupedLayout();

        public UwpListViewWithColumns()
        {
            _itemsRepeater = new ItemsRepeater
            {
                Layout = _groupedLayout,
                VerticalAlignment = Windows.UI.Xaml.VerticalAlignment.Top
            };

            View.Content = _itemsRepeater;
        }

        // The source list that _wrappedItemsSource was created from. Used so we only rebuild the
        // wrapper when the underlying list reference actually changes, not on every render.
        private object _wrappedItemsSourceSource;
        private MyAppendedObservableLists<object> _wrappedItemsSource;

        protected override void ApplyProperties(Vx.Views.ListViewWithColumns oldView, Vx.Views.ListViewWithColumns newView)
        {
            base.ApplyProperties(oldView, newView);

            View.Background = newView.BackgroundColor.ToUwpBrush();

            _itemsRepeater.Margin = newView.Padding.ToUwp();

            _groupedLayout.MinColumnWidth = newView.MinColumnWidth;

            _itemsRepeater.DataContext = newView.ItemTemplate;

            if (!object.ReferenceEquals(oldView?.Items, newView.Items))
            {
                // For some reason we need to cast this for it to work correctly in .NET 10...
                if (newView.Items is MyAppendedObservableLists<object> appendedObservableList)
                {
                    _wrappedItemsSourceSource = null;
                    _wrappedItemsSource = null;
                    _itemsRepeater.ItemsSource = appendedObservableList;
                }
                else if (newView.Items is MyObservableList<object> observableList)
                {
                    // CsWinRT in .NET 10 fails to marshal types that derive from ObservableCollection<T>
                    // (such as MyObservableList and MyHeaderedObservableList) when they're assigned to a
                    // WinRT ItemsSource, throwing "Value does not fall within the expected range." right
                    // inside set_ItemsSource (before any item is even enumerated).
                    //
                    // MyAppendedObservableLists is a plain IList + INotifyCollectionChanged implementation
                    // (it does NOT derive from ObservableCollection), and CsWinRT projects it correctly.
                    // So we wrap the observable list in one (appending an empty list to satisfy its
                    // minimum of two lists) to get reliable projection while preserving change tracking.
                    // We cache the wrapper against its source list so we don't create a new wrapper (and
                    // re-assign ItemsSource) unnecessarily.
                    if (!object.ReferenceEquals(_wrappedItemsSourceSource, observableList))
                    {
                        _wrappedItemsSourceSource = observableList;
                        _wrappedItemsSource = new MyAppendedObservableLists<object>(observableList, System.Array.Empty<object>());
                    }

                    _itemsRepeater.ItemsSource = _wrappedItemsSource;
                }
                else
                {
                    _wrappedItemsSourceSource = null;
                    _wrappedItemsSource = null;
                    _itemsRepeater.ItemsSource = newView.Items;
                }
            }

            if (newView.ItemTemplate != null)
            {
                if (_itemsRepeater.ItemTemplate == null)
                {
                    _itemsRepeater.ItemTemplate = new UwpDataTemplateView.Factory(newView.ItemTemplate);
                }
            }
            else
            {
                if (_itemsRepeater.ItemTemplate != null)
                {
                    _itemsRepeater.ItemTemplate = null;
                }
            }
        }

        public partial class GroupedLayout : VirtualizingLayout
        {
            private double _minColumnWidth = 300;
            public double MinColumnWidth
            {
                get => _minColumnWidth;
                set
                {
                    if (value <= 0 || double.IsInfinity(value) || double.IsNaN(value))
                    {
                        throw new ArgumentException("MinColumnWidth must be finite and positive");
                    }

                    if (value != _minColumnWidth)
                    {
                        _minColumnWidth = value;
                        InvalidateMeasure();
                    }
                }
            }

            protected override void InitializeForContextCore(VirtualizingLayoutContext context)
            {
                var state = new GroupedLayoutState(context);
                context.LayoutState = state;
                base.InitializeForContextCore(context);
            }

            protected override void UninitializeForContextCore(VirtualizingLayoutContext context)
            {
                context.LayoutState = null;
                base.UninitializeForContextCore(context);
            }

            protected override void OnItemsChangedCore(VirtualizingLayoutContext context, object source, NotifyCollectionChangedEventArgs args)
            {
                var state = (GroupedLayoutState)context.LayoutState;

                switch (args.Action)
                {
                    case NotifyCollectionChangedAction.Add:
                        foreach (var newItem in args.NewItems)
                            _newItems.Add(newItem);
                        state.OnAdd(args.NewStartingIndex, args.NewItems.Count);
                        break;
                    case NotifyCollectionChangedAction.Move:
                        state.OnMove(args.OldStartingIndex, args.NewStartingIndex, args.NewItems.Count);
                        break;
                    case NotifyCollectionChangedAction.Remove:
                        foreach (var oldItem in args.OldItems)
                            _newItems.Remove(oldItem);
                        state.OnRemove(args.OldStartingIndex, args.OldItems.Count);
                        break;
                    case NotifyCollectionChangedAction.Replace:
                        state.OnReplace(args.NewStartingIndex, args.NewItems.Count);
                        break;
                    case NotifyCollectionChangedAction.Reset:
                        _newItems.Clear();
                        state.Clear();
                        break;
                }

                base.OnItemsChangedCore(context, source, args);
            }

            private const double ColumnSpacing = 0;
            private const double AfterHeaderSpacing = 0;
            private const double ItemSpacing = 0;
            private const double AfterGroupSpacing = 0;

            private class ArrangeRecord
            {
                public object Item;
                public Rect Rect;
            }

            private static readonly TimeSpan AnimationDuration = TimeSpan.FromMilliseconds(400);
            private readonly ConditionalWeakTable<UIElement, ArrangeRecord> _lastArranged = new ConditionalWeakTable<UIElement, ArrangeRecord>();
            private readonly HashSet<object> _newItems = new HashSet<object>(ReferenceEqualityComparer.Instance);

            private void ArrangeAnimated(UIElement element, object item, Rect rect)
            {
                element.Arrange(rect);

                var record = _lastArranged.GetValue(element, _ => new ArrangeRecord());
                bool sameItem = ReferenceEquals(record.Item, item);
                var oldRect = record.Rect;
                record.Item = item;
                record.Rect = rect;

                try
                {
                    if (_newItems.Remove(item))
                    {
                        var visual = ElementCompositionPreview.GetElementVisual(element);
                        var fade = visual.Compositor.CreateScalarKeyFrameAnimation();
                        fade.InsertKeyFrame(0, 0);
                        fade.InsertKeyFrame(1, 1);
                        fade.Duration = AnimationDuration;
                        visual.StartAnimation("Opacity", fade);
                    }
                    else if (sameItem && (oldRect.X != rect.X || oldRect.Y != rect.Y))
                    {
                        // Only animate when the same item moved, so recycled elements and scrolling don't animate
                        var visual = ElementCompositionPreview.GetElementVisual(element);
                        ElementCompositionPreview.SetIsTranslationEnabled(element, true);
                        var slide = visual.Compositor.CreateVector3KeyFrameAnimation();
                        slide.InsertKeyFrame(0, new Vector3((float)(oldRect.X - rect.X), (float)(oldRect.Y - rect.Y), 0));
                        slide.InsertKeyFrame(1, Vector3.Zero);
                        slide.Duration = AnimationDuration;
                        visual.StartAnimation("Translation", slide);
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine(ex);
                }
            }

            private Size _currMeasuredSize;
            protected override Size MeasureOverride(VirtualizingLayoutContext context, Size availableSize)
            {
                // Note that you MUST call GetOrCreateElement on any items that are in the realized region... that's how
                // the control tracks which elements it shouldn't dispose.

                // It's easier to not support infinite width, and none of my scenarios need it, so not worth spending time implementing it
                if (double.IsInfinity(availableSize.Width))
                    throw new ArgumentException("This panel doesn't support infinite width");

                // If there's no width, there's nothing we can do.
                if (availableSize.Width == 0)
                    return new Size(0, 0);

                var state = (GroupedLayoutState)context.LayoutState;
                bool widthChanged = state.AvailableWidth != availableSize.Width;
                state.AvailableWidth = availableSize.Width;

                var colInfo = GetColumnInfo(availableSize);

                Size availableSizeForElements = new Size(colInfo.ColumnWidth, double.PositiveInfinity);
                double y = 0;
                int i = 0;
                int col = 0;
                double currRowHeight = 0;

                while (i < context.ItemCount)
                {
                    if (col >= colInfo.NumberOfColumns)
                    {
                        // Start a new row
                        y += currRowHeight + AfterGroupSpacing;
                        col = 0;
                        currRowHeight = 0;
                    }

                    var colSize = MeasureColumn(
                        context,
                        state,
                        availableSizeForElements,
                        headerIndex: i,
                        startingY: y,
                        widthChanged: widthChanged,
                        nextHeaderIndex: out i);

                    currRowHeight = Math.Max(currRowHeight, colSize.Height);

                    col++;
                }

                y += currRowHeight;

                _currMeasuredSize = new Size(availableSize.Width, y);
                return _currMeasuredSize;
            }

            private Size MeasureColumn(VirtualizingLayoutContext context, GroupedLayoutState state, Size availableSizeForElements, int headerIndex, double startingY, bool widthChanged, out int nextHeaderIndex)
            {
                // Note that you MUST call GetOrCreateElement on any items that are in the realized region... that's how
                // the control tracks which elements it shouldn't dispose.

                double y = startingY;
                int i = headerIndex;

                var header = state.GetItemAt(headerIndex);
                //if (widthChanged || header.Height == null)
                {
                    var headerEl = context.GetOrCreateElementAt(headerIndex);
                    headerEl.Measure(availableSizeForElements);
                    header.Height = headerEl.DesiredSize.Height;
                }

                y += header.Height.Value + AfterHeaderSpacing;

                i++;

                while (i < context.ItemCount)
                {
                    if (context.GetItemAt(i) is ICollapsibleHeader)
                    {
                        // End of column
                        break;
                    }

                    var item = state.GetItemAt(i);

                    // Logic technically ignores height of item, but heights are short enough it shouldn't matter
                    if (y < context.RealizationRect.Top
                        || y > context.RealizationRect.Bottom)
                    {
                        y += item.Height.GetValueOrDefault(40);
                    }
                    else
                    {
                        // Theoretically since tasks/events are removed and then added back when edited, we know they can never change size...
                        // Therefore we can store their measured size, and only call measure if their width changed or height unknown...
                        // However this didn't work in reality, not sure why.

                        //if (widthChanged || item.Height == null)
                        {
                            var itemEl = context.GetOrCreateElementAt(i);
                            itemEl.Measure(availableSizeForElements);
                            item.Height = itemEl.DesiredSize.Height;
                        }

                        y += item.Height.Value;
                    }

                    // Include item spacing
                    y += ItemSpacing;

                    i++;
                }

                // Remove last item spacing (since no item after it)
                y -= ItemSpacing;

                nextHeaderIndex = i;
                return new Size(availableSizeForElements.Width, y - startingY);
            }

            protected override Size ArrangeOverride(VirtualizingLayoutContext context, Size finalSize)
            {
                // Note that you MUST call GetOrCreateElement on any items that are in the realized region... that's how
                // the control tracks which elements it shouldn't dispose.

                // It's easier to not support infinite width, and none of my scenarios need it, so not worth spending time implementing it
                if (double.IsInfinity(finalSize.Width))
                    throw new ArgumentException("This panel doesn't support infinite width");

                // If there's no width, there's nothing we can do.
                if (finalSize.Width == 0)
                    return new Size(0, 0);

                var state = (GroupedLayoutState)context.LayoutState;
                var colInfo = GetColumnInfo(finalSize);
                bool widthChanged = state.AvailableWidth != finalSize.Width;

                double y = 0;
                int i = 0;
                int col = 0;
                double currRowHeight = 0;

                while (i < context.ItemCount)
                {
                    if (col >= colInfo.NumberOfColumns)
                    {
                        // Start a new row
                        y += currRowHeight + AfterGroupSpacing;
                        col = 0;
                        currRowHeight = 0;
                    }

                    var colSize = ArrangeColumn(
                        context,
                        state,
                        colInfo,
                        col,
                        headerIndex: i,
                        startingY: y,
                        widthChanged: widthChanged,
                        nextHeaderIndex: out i);

                    currRowHeight = Math.Max(currRowHeight, colSize.Height);

                    col++;
                }

                y += currRowHeight;

                var actualFinalSize = new Size(finalSize.Width, y);
                return actualFinalSize;
            }



            private Size ArrangeColumn(VirtualizingLayoutContext context, GroupedLayoutState state, ColumnInfo colInfo, int col, int headerIndex, double startingY, bool widthChanged, out int nextHeaderIndex)
            {
                // Note that you MUST call GetOrCreateElement on any items that are in the realized region... that's how
                // the control tracks which elements it shouldn't dispose.

                double y = startingY;
                double x = col * colInfo.ColumnWidth + ColumnSpacing * col;
                int i = headerIndex;

                var header = state.GetItemAt(headerIndex);
                var headerEl = context.GetOrCreateElementAt(headerIndex);
                ArrangeAnimated(headerEl, context.GetItemAt(headerIndex), new Rect(x, y, colInfo.ColumnWidth, headerEl.DesiredSize.Height));
                y += headerEl.DesiredSize.Height + AfterHeaderSpacing;

                i++;

                while (i < context.ItemCount)
                {
                    if (context.GetItemAt(i) is ICollapsibleHeader)
                    {
                        // End of column
                        break;
                    }

                    var item = state.GetItemAt(i);

                    // Logic technically ignores height of item, but heights are short enough it shouldn't matter
                    if (y < context.RealizationRect.Top
                        || y > context.RealizationRect.Bottom)
                    {
                        y += item.Height.GetValueOrDefault(40);
                    }
                    else
                    {
                        var el = context.GetOrCreateElementAt(i);
                        //if (widthChanged || !item.Arranged)
                        {
                            ArrangeAnimated(el, context.GetItemAt(i), new Rect(x, y, colInfo.ColumnWidth, el.DesiredSize.Height));
                        }

                        y += el.DesiredSize.Height;
                    }

                    // Include item spacing
                    y += ItemSpacing;

                    i++;
                }

                // Remove last item spacing (since no item after it)
                y -= ItemSpacing;

                nextHeaderIndex = i;
                return new Size(colInfo.ColumnWidth, y - startingY);
            }

            private class ColumnInfo
            {
                public double ColumnWidth { get; set; }
                public int NumberOfColumns { get; set; }
            }

            private ColumnInfo GetColumnInfo(Size availableSize)
            {
                // EntireWidth = ColumnWidth * Columns + ColumnSpacing * (Columns - 1)
                // ColumnWidth = (ColumnSpacing + EntireWidth - Columns * ColumnSpacing) / Columns
                // Columns = (ColumnSpacing + EntireWidth) / (ColumnSpacing + ColumnWidth)

                // Say available size is 1,000 and min column width is 200, then this would be 5 columns
                // Say available size is 1,100 and min column width is 200, then this would be 5.5 truncated to 5 columns
                int numberOfColumns = (int)((ColumnSpacing + availableSize.Width) / (ColumnSpacing + MinColumnWidth));

                // If there's not enough space for one column, we'll still have one column
                if (numberOfColumns <= 0)
                    numberOfColumns = 1;

                // And then figure out desired column width given how many columns we have
                double columnWidth = (ColumnSpacing + availableSize.Width - numberOfColumns * ColumnSpacing) / numberOfColumns;

                return new ColumnInfo()
                {
                    NumberOfColumns = numberOfColumns,
                    ColumnWidth = columnWidth
                };
            }

            public bool StretchIfOnlyOneChild
            {
                get { return (bool)GetValue(StretchIfOnlyOneChildProperty); }
                set { SetValue(StretchIfOnlyOneChildProperty, value); }
            }

            // Using a DependencyProperty as the backing store for StretchIfOnlyOneChild.  This enables animation, styling, binding, etc...
            public static readonly DependencyProperty StretchIfOnlyOneChildProperty =
                DependencyProperty.Register("StretchIfOnlyOneChild", typeof(bool), typeof(GroupedLayout), new PropertyMetadata(false, OnMeasureAffectingPropertyChanged));

            private static void OnMeasureAffectingPropertyChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
            {
                (sender as GroupedLayout).OnMeasureAffectingPropertyChanged(e);
            }

            private void OnMeasureAffectingPropertyChanged(DependencyPropertyChangedEventArgs e)
            {
                base.InvalidateMeasure();
            }
        }

        internal class GroupedItem
        {
            public double? Height { get; set; }

            public Rect? Position { get; internal set; }
        }

        internal class GroupedLayoutState
        {
            internal List<GroupedItem> _items = new List<GroupedItem>();
            private VirtualizingLayoutContext _context;

            public GroupedLayoutState(VirtualizingLayoutContext context)
            {
                this._context = context;
            }

            public double AvailableWidth { get; internal set; }

            internal GroupedItem GetItemAt(int index)
            {
                if (index < 0)
                {
                    throw new IndexOutOfRangeException();
                }

                if (index > _items.Count)
                {
                    throw new InvalidOperationException("An item must have been skipped");
                }

                if (index < _items.Count)
                {
                    return _items[index];
                }
                else
                {
                    GroupedItem item = new GroupedItem();
                    _items.Add(item);
                    return item;
                }
            }

            internal void Clear()
            {
                _items.Clear();
            }

            internal void ClearPosition(int index)
            {
                //if (index >= _items.Count)
                //{
                //    // Item was added/removed but we haven't realized that far yet
                //    return;
                //}

                //int numToRemove = _items.Count - index;
                //_items.RemoveRange(index, numToRemove);
            }

            internal void ClearPositions()
            {
            }

            internal void RecycleElementAt(int index)
            {
                if (index < _items.Count)
                {
                    //var item = GetItemAt(index);
                    //if (item.Element != null)
                    //{
                    //    _context.RecycleElement(item.Element);
                    //}
                }
            }

            internal void OnAdd(int index, int count)
            {
                for (var i = 0; i < count; i++)
                {
                    _items.Insert(index + i, new GroupedItem());
                }
            }

            internal void OnMove(int oldIndex, int newIndex, int count)
            {
                var movedItems = _items.Skip(oldIndex).Take(count).ToArray();
                _items.RemoveRange(oldIndex, count);
                _items.InsertRange(newIndex, movedItems);
            }

            internal void OnRemove(int index, int count)
            {
                for (var i = 0; i < count; i++)
                {
                    RecycleElementAt(index + 1);
                }

                _items.RemoveRange(index, count);
            }

            internal void OnReplace(int index, int count)
            {
                OnRemove(index, count);
                OnAdd(index, count);
            }
        }
    }
}
