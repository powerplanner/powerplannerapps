using PowerPlannerAppDataLibrary.Helpers;
using PowerPlannerAppDataLibrary.ViewItems;
using PowerPlannerAppDataLibrary.ViewLists;
using PowerPlannerAppDataLibrary.ViewModels.MainWindow.MainScreen.Schedule;
using System;
using System.Drawing;
using System.Linq;
using Vx.Extensions;
using Vx.Views;

namespace PowerPlannerAppDataLibrary.Components
{
    public partial class ScheduleViewComponent : VxComponent
    {
        private const float COL_WIDTH = 200;
        private const float COL_PADDING = 8;
        private const float INITIAL_MARGIN = 6;
        private const float HEIGHT_OF_HOUR = 80;
        private const float TIMES_COLUMN_WIDTH = 50;
        private const float DAYS_ROW_HEIGHT = 32;
        private const float ALL_DAY_ITEM_HEIGHT = 30;
        private const float ALL_DAY_ITEM_SPACING = 1;

        private const float COLUMN_GAP = 2;

        private bool _arrangersInitialized;

        private VxState<DayScheduleItemsArranger.EventItem> ExpandedTaskOrEvent = new VxState<DayScheduleItemsArranger.EventItem>(null);

        public ScheduleViewModel ViewModel { get; set; }

        public Thickness NookInsets { get; set; }

        protected override View Render()
        {
            Subscribe(ViewModel);

            if (!_arrangersInitialized)
            {
                ViewModel.InitializeArrangers(HEIGHT_OF_HOUR, ScheduleItemComponent.SPACING_WITH_NO_ADDITIONAL, ScheduleItemComponent.SPACING_WITH_ADDITIONAL, ScheduleItemComponent.WIDTH_OF_COLLAPSED_ITEM);
                _arrangersInitialized = true;
            }

            var frame = new FrameLayout
            {
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                Tapped = () => ExpandedTaskOrEvent.Value = null
            };

            DateTime today = DateTime.Today;
            DateTime startTime = today.Add(ViewModel.StartTime);
            DateTime endTime = today.Add(ViewModel.EndTime);

            int maxAllDayItems = 0;
            double maxArrangerHeight = 0;
            for (int i = 0; i < 7; i++)
            {
                var dayArranger = ViewModel.Items[ViewModel.StartDate.AddDays(i).DayOfWeek];
                maxAllDayItems = Math.Max(maxAllDayItems, dayArranger.HolidayAndAllDayItems.Count);
                maxArrangerHeight = Math.Max(maxArrangerHeight, dayArranger.TotalHeight);
            }
            float allDayHeight = maxAllDayItems * (ALL_DAY_ITEM_HEIGHT + ALL_DAY_ITEM_SPACING);
            float scheduleTop = DAYS_ROW_HEIGHT + allDayHeight;

            // The arrangers' height also accounts for expanded tasks/events extending past the last hour
            float contentHeight = INITIAL_MARGIN + Math.Max(((endTime - startTime).Hours + 1) * HEIGHT_OF_HOUR, (float)maxArrangerHeight) + 55;

            for (DateTime time = startTime; endTime >= time; time = time.AddHours(1))
            {
                frame.Children.Add(new TextBlock
                {
                    Text = DateTimeFormatterExtension.Current.FormatAsShortTimeWithoutAmPm(time),
                    FontSize = 16,
                    HorizontalAlignment = HorizontalAlignment.Left,
                    VerticalAlignment = VerticalAlignment.Top,
                    Width = TIMES_COLUMN_WIDTH,
                    Margin = new Thickness(4, scheduleTop + GetTopMargin(time.TimeOfDay, startTime.TimeOfDay), 0, 0)
                });
            }

            int visibleCol = 0;
            for (int i = 0; i < 7; i++)
            {
                DateTime date = ViewModel.StartDate.AddDays(i);
                var arranger = ViewModel.Items[date.DayOfWeek];

                Subscribe(arranger);

                bool hideDay = !arranger.HolidayAndAllDayItems.Any() && !arranger.EventItems.Any() && !arranger.ScheduleItems.Any()
                    && (date.DayOfWeek == DayOfWeek.Saturday || date.DayOfWeek == DayOfWeek.Sunday);
                if (hideDay)
                {
                    continue;
                }

                float left = TIMES_COLUMN_WIDTH + visibleCol * COL_WIDTH;
                visibleCol++;

                if (visibleCol % 2 == 0)
                {
                    frame.Children.Add(new Border
                    {
                        BackgroundColor = Theme.Current.BackgroundAlt1Color,
                        HorizontalAlignment = HorizontalAlignment.Left,
                        VerticalAlignment = VerticalAlignment.Stretch,
                        Width = COL_WIDTH,
                        Margin = new Thickness(left, 0, 0, 0)
                    });
                }

                frame.Children.Add(new TextBlock
                {
                    Text = date.ToString("dddd"),
                    FontWeight = FontWeights.SemiBold,
                    HorizontalAlignment = HorizontalAlignment.Left,
                    VerticalAlignment = VerticalAlignment.Top,
                    Width = COL_WIDTH - COL_PADDING,
                    Margin = new Thickness(left + COL_PADDING, 6, 0, 0)
                });

                float allDayTop = DAYS_ROW_HEIGHT;
                foreach (var obj in arranger.HolidayAndAllDayItems)
                {
                    View allDayView = null;
                    if (obj is ViewItemHoliday holiday)
                    {
                        allDayView = new Border
                        {
                            BackgroundColor = Color.FromArgb(228, 0, 137),
                            CornerRadius = 6,
                            Tapped = () => ViewModel.MainScreenViewModel?.ViewHoliday(holiday),
                            Content = new TextBlock
                            {
                                Text = holiday.Name,
                                Margin = new Thickness(6),
                                WrapText = false,
                                TextColor = Color.White,
                                FontSize = Theme.Current.CaptionFontSize,
                                FontWeight = FontWeights.SemiBold
                            }
                        };
                    }
                    else if (obj is ViewItemTaskOrEvent taskOrEvent)
                    {
                        allDayView = new MainCalendarItemComponent
                        {
                            Item = taskOrEvent,
                            ViewModel = ViewModel,
                            ShowItem = i => ViewModel.MainScreenViewModel?.ShowItem(i)
                        };
                    }

                    if (allDayView == null)
                    {
                        continue;
                    }

                    frame.Children.Add(new FrameLayout
                    {
                        Width = COL_WIDTH - COL_PADDING * 2,
                        Height = ALL_DAY_ITEM_HEIGHT,
                        HorizontalAlignment = HorizontalAlignment.Left,
                        VerticalAlignment = VerticalAlignment.Top,
                        Margin = new Thickness(left + COL_PADDING, allDayTop, 0, 0),
                        Children = { allDayView }
                    });
                    allDayTop += ALL_DAY_ITEM_HEIGHT + ALL_DAY_ITEM_SPACING;
                }

                foreach (var s in arranger.ScheduleItems)
                {
                    GetHorizontalPlacement(s, left, out float itemLeft, out float width);
                    var item = s;

                    frame.Children.Add(new FrameLayout
                    {
                        Width = width,
                        Height = (float)s.Height,
                        HorizontalAlignment = HorizontalAlignment.Left,
                        VerticalAlignment = VerticalAlignment.Top,
                        Margin = new Thickness(itemLeft, scheduleTop + INITIAL_MARGIN + (float)s.TopOffset, 0, 0),
                        Tapped = delegate
                        {
                            if (ViewModel.LayoutMode == ScheduleViewModel.LayoutModes.Normal)
                            {
                                ViewModel.ViewClass(item.Item.Class);
                            }
                            else
                            {
                                ViewModel.EditTimes(item.Item, useNewStyle: true);
                            }
                        },
                        Opacity = arranger.HasHolidays ? 0.7f : 1.0f,
                        Children =
                        {
                            new ScheduleItemComponent
                            {
                                ScheduleItem = item
                            }
                        }
                    });
                }

                if (arranger.HasHolidays)
                {
                    frame.Children.Add(new Border
                    {
                        BackgroundColor = Color.FromArgb(80, 228, 0, 137),
                        HorizontalAlignment = HorizontalAlignment.Left,
                        VerticalAlignment = VerticalAlignment.Stretch,
                        Width = COL_WIDTH,
                        Margin = new Thickness(left, scheduleTop + INITIAL_MARGIN, 0, 0)
                    });
                }

                // Reverse the order so that when items expand, they appear on top of the items beneath them.
                // Added after the holiday overlay so that the items remain clickable.
                foreach (var e in arranger.EventItems.Reverse())
                {
                    bool isExpanded = ExpandedTaskOrEvent.Value == e;
                    GetHorizontalPlacement(e, left, out float eventLeft, out float eventWidth);

                    if (isExpanded)
                    {
                        // Expanded items span the full column so that all the items can be read
                        eventLeft = left + COL_PADDING;
                        eventWidth = COL_WIDTH - COL_PADDING * 2;
                    }
                    else if (e.IsCollapsedMode && e.NumOfColumns == 1)
                    {
                        // Keep the collapsed item narrow so it doesn't steal the clicks of the class beside it
                        eventWidth = ScheduleItemComponent.WIDTH_OF_COLLAPSED_ITEM;
                        if (e.AdditionalItems != null && e.AdditionalItems.Count > 0)
                        {
                            eventWidth += ExpandableTaskOrEventComponent.ADDITIONAL_CIRCLES_MARGIN + ExpandableTaskOrEventComponent.ADDITIONAL_CIRCLES_WIDTH;
                        }
                    }

                    frame.Children.Add(new FrameLayout
                    {
                        Width = eventWidth,
                        HorizontalAlignment = HorizontalAlignment.Left,
                        VerticalAlignment = VerticalAlignment.Top,
                        Margin = new Thickness(eventLeft, scheduleTop + INITIAL_MARGIN + (float)e.TopOffset, 0, 0),
                        Children =
                        {
                            ExpandableTaskOrEventComponent.CreateView(e, ExpandedTaskOrEvent.Value, exp => ExpandedTaskOrEvent.Value = exp, ViewModel)
                        }
                    });
                }

                if (arranger.IsDifferentSemester)
                {
                    frame.Children.Add(new DifferentSemesterComponent
                    {
                        HorizontalAlignment = HorizontalAlignment.Left,
                        VerticalAlignment = VerticalAlignment.Stretch,
                        Width = COL_WIDTH,
                        Margin = new Thickness(left, 0, 0, 0),
                        OnOpenSemester = ViewModel.MainScreenViewModel.OpenOrShowYears
                    });
                }
            }

            frame.Width = TIMES_COLUMN_WIDTH + Math.Max(visibleCol, 1) * COL_WIDTH;
            frame.Height = scheduleTop + contentHeight;

            return new Border
            {
                BackgroundColor = Theme.Current.BackgroundColor,
                CornerRadius = Theme.Current.CornerRadius,
                Content = new ScrollView(frame)
                {
                    HorizontalScrollEnabled = true,
                    MaximumZoomScale = 1.0f,
                    MinimumZoomScale = 0.3f
                }
            };
        }

        private static void GetHorizontalPlacement(DayScheduleItemsArranger.BaseScheduleItem item, float columnLeft, out float itemLeft, out float width)
        {
            // Schedule items are shifted over (LeftOffset) to make room for collapsed tasks/events beside them
            float availableWidth = COL_WIDTH - COL_PADDING * 2 - (float)item.LeftOffset;
            float columnWidth = availableWidth / item.NumOfColumns;
            itemLeft = columnLeft + COL_PADDING + (float)item.LeftOffset + columnWidth * item.Column;
            width = columnWidth - (item.NumOfColumns > 1 ? COLUMN_GAP : 0);
        }

        private static float GetTopMargin(TimeSpan itemTime, TimeSpan baseTime)
        {
            return INITIAL_MARGIN + (float)Math.Max((itemTime - baseTime).TotalHours * HEIGHT_OF_HOUR, 0);
        }
    }
}
