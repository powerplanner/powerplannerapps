using InterfacesUWP;
using Microsoft.UI.Xaml.Controls;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Vx.Uwp.Views;
using Vx.Views;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media;

namespace Vx.Uwp
{
    public static class VxUwpExtensions
    {
        private static List<Tuple<Func<View, bool>, Func<View, NativeView>>> _customViews = new List<Tuple<Func<View, bool>, Func<View, NativeView>>>();

        public static void RegisterCustomView(Func<View, bool> predicate, Func<View, NativeView> create)
        {
            _customViews.Add(new Tuple<Func<View, bool>, Func<View, NativeView>>(predicate, create));
        }

        static VxUwpExtensions()
        {
            Theme.Current = new VxUwpTheme();
            VxPlatform.Current = Platform.Uwp;
            VxDeviceType.Current = DeviceInfo.DeviceFamily == DeviceFamily.Mobile ? DeviceType.Phone : DeviceType.Desktop;

            NativeView.CreateNativeView = view =>
            {
                foreach (var customView in _customViews)
                {
                    if (customView.Item1(view))
                    {
                        return customView.Item2(view);
                    }
                }

                if (view is Vx.Views.VxComponent c)
                {
                    return new UwpVxComponent(c);
                }

                if (view is Vx.Views.TextBlock)
                {
                    return new UwpTextBlock();
                }

                if (view is Vx.Views.LinearLayout)
                {
                    return new UwpLinearLayout();
                }

                if (view is Vx.Views.FrameLayout)
                {
                    return new UwpFrameLayout();
                }

                if (view is Vx.Views.ListItemButton)
                {
                    return new UwpListItemButton();
                }

                if (view is Vx.Views.TransparentContentButton)
                {
                    return new UwpTransparentContentButton();
                }

                if (view is TransparentContentMenuButton)
                {
                    return new UwpTransparentContentMenuButton();
                }

                if (view is Vx.Views.Button)
                {
                    if (view is Vx.Views.TextButton)
                    {
                        return new UwpTextButton();
                    }
                    else if (view is Vx.Views.AccentButton)
                    {
                        return new UwpAccentButton();
                    }
                    else if (view is Vx.Views.DestructiveButton)
                    {
                        return new UwpDestructiveButton();
                    }
                    return new UwpButton();
                }

                if (view is Vx.Views.TextBox)
                {
                    if (view is Vx.Views.PasswordBox)
                    {
                        return new UwpPasswordBox();
                    }

                    return new UwpTextBox();
                }

                if (view is Vx.Views.FontIcon)
                {
                    return new UwpFontIcon();
                }

                if (view is Vx.Views.ScrollView)
                {
                    return new UwpScrollView();
                }

                if (view is Vx.Views.NumberTextBox)
                {
                    return new UwpNumberTextBox();
                }

                if (view is Vx.Views.Switch)
                {
                    return new UwpSwitch();
                }

                if (view is Vx.Views.CheckBox)
                {
                    return new UwpCheckBox();
                }

                if (view is Vx.Views.TimePicker)
                {
                    if (view is Vx.Views.EndTimePicker)
                    {
                        return new UwpEndTimePicker();
                    }

                    return new UwpTimePicker();
                }

                if (view is Vx.Views.ComboBox)
                {
                    return new UwpComboBox();
                }

                if (view is Vx.Views.Border)
                {
                    return new UwpBorder();
                }

                if (view is Vx.Views.DatePicker)
                {
                    return new UwpDatePicker();
                }

                if (view is Vx.Views.ColorPicker)
                {
                    return new UwpColorPicker();
                }

                if (view is Vx.Views.AdaptiveGridPanel)
                {
                    return new UwpAdaptiveGridPanel();
                }

                if (view is Vx.Views.SlideView)
                {
                    return new UwpSlideView();
                }

                if (view is Vx.Views.ListView)
                {
                    if (view is Vx.Views.ListViewWithColumns)
                    {
                        return new UwpListViewWithColumns();
                    }

                    return new UwpListView();
                }

                if (view is Vx.Views.ZoomableImageView)
                {
                    // Needs to be before normal ImageView since it's a subclass
                    return new UwpZoomableImageView();
                }

                if (view is Vx.Views.ImageView)
                {
                    return new UwpImageView();
                }

                if (view is Vx.Views.ProgressBar)
                {
                    return new UwpProgressBar();
                }

                if (view is Vx.Views.PagedViewModelPresenterView)
                {
                    return new UwpPagedViewModelPresenterView();
                }

                if (view is Vx.Views.NativeContentContainer)
                {
                    return new UwpNativeContentContainer();
                }

                if (view is Vx.Views.WrapGrid)
                {
                    return new UwpWrapGrid();
                }

                if (view is Vx.Views.CustomColorPicker)
                {
                    return new UwpCustomColorPicker();
                }

#if DEBUG
                if (System.Diagnostics.Debugger.IsAttached)
                {
                    System.Diagnostics.Debugger.Break();
                }
#endif
                throw new NotImplementedException("Unknown view. UWP hasn't implemented this.");
            };

            NativeView.ShowContextMenu = ShowContextMenu;
        }

        private static void ShowContextMenu(ContextMenu contextMenu, View view)
        {
            ShowContextMenu(contextMenu, view.NativeView.View as FrameworkElement);
        }

        public static void ShowContextMenu(ContextMenu contextMenu, FrameworkElement frameworkElement)
        {
            var menuFlyout = new MenuFlyout();
            var contextMenuItems = contextMenu.Items.Where(i => i != null).ToArray();

            foreach (var item in contextMenuItems)
            {
                menuFlyout.Items.Add(item.ToUwp());
            }

            menuFlyout.ShowAt(frameworkElement);
        }

        private static MenuFlyoutItemBase ToUwp(this IMenuItem item)
        {
            if (item is MenuItem cmItem)
            {
                if (cmItem.SubItems != null && cmItem.SubItems.Any(i => i != null))
                {
                    var flyoutItem = new MenuFlyoutSubItem
                    {
                        Text = cmItem.Text
                    };

                    if (cmItem.Glyph != null)
                    {
                        flyoutItem.Icon = new SymbolIcon(ToUwpSymbol(cmItem.Glyph));
                    }

                    foreach (var subItem in cmItem.SubItems.Where(i => i != null))
                    {
                        flyoutItem.Items.Add(subItem.ToUwp());
                    }

                    return flyoutItem;
                }
                else
                {
                    var flyoutItem = new MenuFlyoutItem()
                    {
                        Text = cmItem.Text
                    };

                    if (cmItem.Glyph != null)
                    {
                        flyoutItem.Icon = new SymbolIcon(ToUwpSymbol(cmItem.Glyph));
                    }

                    flyoutItem.Click += delegate
                    {
                        cmItem.Click?.Invoke();
                    };

                    return flyoutItem;
                }
            }
            else if (item is MenuSeparator)
            {
                return new MenuFlyoutSeparator();
            }
            else if (item is MenuRadioItem cmRadioItem)
            {
                var flyoutItem = new RadioMenuFlyoutItem
                {
                    Text = cmRadioItem.Text,
                    GroupName = cmRadioItem.GroupName,
                    IsChecked = cmRadioItem.IsChecked
                };

                flyoutItem.Click += delegate
                {
                    cmRadioItem.Click?.Invoke();
                };

                return flyoutItem;
            }
            else
            {
                throw new NotImplementedException();
            }
        }

        public static FrameworkElement Render(this VxComponent component)
        {
            if (component.NativeComponent != null && component.NativeComponent.TryGetTarget(out INativeComponent existing))
            {
                return existing as UwpNativeComponent;
            }

            var nativeComponent = new UwpNativeComponent(component);
            component.InitializeForDisplay(nativeComponent);
            return nativeComponent;
        }

        internal static FrameworkElement CreateFrameworkElement(this View view)
        {
            if (view == null)
            {
                return null;
            }

            return view.CreateNativeView(null).View as FrameworkElement;
        }

        public static Windows.UI.Color ToUwpColor(this System.Drawing.Color color)
        {
            return Windows.UI.Color.FromArgb(color.A, color.R, color.G, color.B);
        }

        public static SolidColorBrush ToUwpBrush(this System.Drawing.Color color)
        {
            return new SolidColorBrush(color.ToUwpColor());
        }

        internal static Windows.UI.Text.FontWeight ToUwp(this FontWeights fontWeight)
        {
            switch (fontWeight)
            {
                case FontWeights.Bold:
                    return Windows.UI.Text.FontWeights.Bold;

                case FontWeights.SemiBold:
                    return Windows.UI.Text.FontWeights.SemiBold;

                case FontWeights.SemiLight:
                    return Windows.UI.Text.FontWeights.SemiLight;

                default:
                    return Windows.UI.Text.FontWeights.Normal;
            }
        }

        internal static Windows.UI.Xaml.HorizontalAlignment ToUwp(this Vx.Views.HorizontalAlignment horizontalAlignment)
        {
            switch (horizontalAlignment)
            {
                case Vx.Views.HorizontalAlignment.Left:
                    return Windows.UI.Xaml.HorizontalAlignment.Left;

                case Vx.Views.HorizontalAlignment.Center:
                    return Windows.UI.Xaml.HorizontalAlignment.Center;

                case Vx.Views.HorizontalAlignment.Right:
                    return Windows.UI.Xaml.HorizontalAlignment.Right;

                default:
                    return Windows.UI.Xaml.HorizontalAlignment.Stretch;
            }
        }

        internal static TextAlignment ToUwpTextAlignment(this Vx.Views.HorizontalAlignment horizontalAlignment)
        {
            switch (horizontalAlignment)
            {
                case Vx.Views.HorizontalAlignment.Left:
                    return TextAlignment.Start;

                case Vx.Views.HorizontalAlignment.Center:
                    return TextAlignment.Center;

                case Vx.Views.HorizontalAlignment.Right:
                    return TextAlignment.End;

                default:
                    return TextAlignment.Start;
            }
        }

        internal static Windows.UI.Xaml.VerticalAlignment ToUwp(this Vx.Views.VerticalAlignment verticalAlignment)
        {
            switch (verticalAlignment)
            {
                case Vx.Views.VerticalAlignment.Center:
                    return Windows.UI.Xaml.VerticalAlignment.Center;

                case Vx.Views.VerticalAlignment.Stretch:
                    return Windows.UI.Xaml.VerticalAlignment.Stretch;

                case Vx.Views.VerticalAlignment.Bottom:
                    return Windows.UI.Xaml.VerticalAlignment.Bottom;

                default:
                    return Windows.UI.Xaml.VerticalAlignment.Top;
            }
        }

        internal static Windows.UI.Xaml.Thickness ToUwp(this Vx.Views.Thickness thickness)
        {
            return new Windows.UI.Xaml.Thickness(thickness.Left, thickness.Top, thickness.Right, thickness.Bottom);
        }

        public static Symbol ToUwpSymbol(this string glyph)
        {
            switch (glyph)
            {
                case MaterialDesign.MaterialDesignIcons.Check:
                    return Symbol.Accept;

                case MaterialDesign.MaterialDesignIcons.Save:
                    return Symbol.Save;

                case MaterialDesign.MaterialDesignIcons.Delete:
                    return Symbol.Delete;

                case MaterialDesign.MaterialDesignIcons.Edit:
                    return Symbol.Edit;

                case MaterialDesign.MaterialDesignIcons.ContentCopy:
                    return Symbol.Copy;

                case MaterialDesign.MaterialDesignIcons.DriveFileMove:
                    return Symbol.MoveToFolder;

                case MaterialDesign.MaterialDesignIcons.SwapHoriz:
                    return Symbol.Switch;

                case MaterialDesign.MaterialDesignIcons.Launch:
                    return Symbol.Go;

                case MaterialDesign.MaterialDesignIcons.Calculate:
                    return Symbol.Calculator;

                case MaterialDesign.MaterialDesignIcons.Close:
                case MaterialDesign.MaterialDesignIcons.Cancel:
                    return Symbol.Cancel;

                case MaterialDesign.MaterialDesignIcons.More:
                case MaterialDesign.MaterialDesignIcons.MoreHoriz:
                    return Symbol.More;

                case MaterialDesign.MaterialDesignIcons.Restore:
                    return Symbol.Redo;

                default:
                    return Symbol.Refresh;
            }
        }
    }
}
