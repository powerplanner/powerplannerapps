using PowerPlannerAppDataLibrary.App;
using PowerPlannerAppDataLibrary.DataLayer;
using PowerPlannerAppDataLibrary.DataLayer.DataItems;
using PowerPlannerAppDataLibrary.Extensions;
using PowerPlannerAppDataLibrary.Helpers;
using PowerPlannerAppDataLibrary.ViewItems;
using PowerPlannerAppDataLibrary.ViewModels.MainWindow.MainScreen;
using PowerPlannerAppDataLibrary.ViewModels.MainWindow.MainScreen.Class;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using Vx.Views;

namespace PowerPlannerAppDataLibrary.Components
{
    public partial class MainCalendarItemComponent : VxComponent
    {
        public required ViewItemTaskOrEvent Item { get; set; }
        public required BaseMainScreenViewModelDescendant ViewModel { get; set; }
        public required Action<ViewItemTaskOrEvent> ShowItem { get; set; }

        protected override void RegisterPropertySubscriptions()
        {
            base.RegisterPropertySubscriptions();
            Subscribe(Item);
        }

        protected override View Render()
        {
            bool isHighPri = Item.Priority == ViewPriority.High && !Item.IsComplete;
            var classColor = Item.Class.Color.ToColor();

            View content = new Border
            {
                BackgroundColor = classColor.Opacity(Item.Priority == ViewPriority.Low ? 0.8 : 1.0),
                CornerRadius = Item.IsComplete ? 0 : 6,
                Content = new TextBlock
                {
                    Text = Item.Name,
                    Margin = new Thickness(6),
                    WrapText = false,
                    TextColor = Color.White,
                    Strikethrough = Item.IsComplete,
                    FontSize = Theme.Current.CaptionFontSize,
                    FontWeight = Item.Priority == ViewPriority.Low ? FontWeights.Normal : FontWeights.SemiBold
                },
                BorderColor = isHighPri ? Theme.Current.ForegroundColor : default,
                BorderThickness = isHighPri ? new Thickness(1) : default
            };

            if (Item.IsComplete)
            {
                content = new LinearLayout
                {
                    Orientation = Orientation.Horizontal,
                    BackgroundColor = classColor,
                    Opacity = 0.7f,
                    Children =
                        {
                            new Border
                            {
                                BackgroundColor = Color.Black,
                                Opacity = 0.3f,
                                Width = 12
                            },

                            content.LinearLayoutWeight(1)
                        }
                };
                content = new Border()
                {
                    CornerRadius = 6,
                    Content = content
                };
            }

            content.Tapped = () => ShowItem(Item);

            content.AllowDragViewItem(Item);



            // Add context menu
            content.ContextMenu = GetContextMenu;

            return content;
        }

        private ContextMenu GetContextMenu()
        {
            return TaskOrEventContextMenu.Generate(Item, ViewModel);
        }
    }
}
