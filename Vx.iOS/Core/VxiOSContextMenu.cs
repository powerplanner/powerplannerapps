using System;
using System.Collections.Generic;
using System.Linq;
using Foundation;
using ToolsPortable;
using UIKit;
using Vx.Views;

namespace Vx.iOS
{
    public static class VxiOSContextMenu
    {
        /// <summary>
        /// Called when generating a context menu or a menu item's click handler throws. Exceptions thrown from these native callbacks would otherwise crash the app.
        /// </summary>
        public static Action<Exception> ExceptionHandler { get; set; }

        internal static void ReportException(Exception ex)
        {
            try
            {
                ExceptionHandler?.Invoke(ex);
            }
            catch { }
        }

        private static void InvokeClick(Action click)
        {
            try
            {
                click?.Invoke();
            }
            catch (Exception ex)
            {
                ReportException(ex);
            }
        }

        public static UIMenu CreateMenu(ContextMenu menu)
        {
            return CreateMenu(menu.Items);
        }

        public static UIMenu CreateMenu(IEnumerable<IMenuItem> contextMenuItems)
        {
            UIMenuElement[] actions = CreateMenuElements(contextMenuItems);
            return UIMenu.Create(actions);
        }

        private static UIMenuElement[] CreateMenuElements(IEnumerable<IMenuItem> contextMenuItems)
        {
            if (contextMenuItems.OfType<MenuSeparator>().Any())
            {
                List<UIMenuElement> groupedActions = new List<UIMenuElement>();
                foreach (var g in SeparatedIntoGroups(contextMenuItems))
                {
                    groupedActions.Add(UIMenu.Create("", null, UIMenuIdentifier.None, UIMenuOptions.DisplayInline, CreateNonSeparatedMenuElements(g)));
                }
                return groupedActions.ToArray();
            }
            else
            {
                return CreateNonSeparatedMenuElements(contextMenuItems);
            }
        }

        private static IEnumerable<IMenuItem[]> SeparatedIntoGroups(IEnumerable<IMenuItem> flatList)
        {
            List<IMenuItem> currGroup = new List<IMenuItem>();
            foreach (var item in flatList)
            {
                if (item is MenuSeparator)
                {
                    if (currGroup.Count > 0)
                    {
                        yield return currGroup.ToArray();
                    }
                    currGroup = new List<IMenuItem>();
                }
                else
                {
                    currGroup.Add(item);
                }
            }
            if (currGroup.Count > 0)
            {
                yield return currGroup.ToArray();
            }
        }

        private static UIMenuElement[] CreateNonSeparatedMenuElements(IEnumerable<IMenuItem> contextMenuItems)
        {
            var actions = new List<UIMenuElement>();

            foreach (var item in contextMenuItems)
            {
                var el = CreateMenuElement(item);
                if (el != null)
                {
                    actions.Add(el);
                }
            }

            return actions.ToArray();
        }

        private static UIMenuElement CreateMenuElement(IMenuItem item)
        {
            if (item is MenuItem cmItem)
            {
                if (cmItem.UseQuickConfirmDelete)
                {
                    // Handle quick confirm delete
                    return UIMenu.Create(cmItem.Text, cmItem.Glyph.GlyphToUIImage(), UIMenuIdentifier.None, default(UIMenuOptions), CreateMenuElements(new MenuItem[]
                    {
                        new MenuItem
                        {
                            Text = PortableLocalizedResources.GetString("String_YesDelete"),
                            Style = MenuItemStyle.Destructive,
                            Glyph = MaterialDesign.MaterialDesignIcons.Delete,
                            Click = cmItem.Click
                        }
                    }));
                }
                else if (cmItem.SubItems != null && cmItem.SubItems.Any(i => i != null))
                {
                    return UIMenu.Create(cmItem.Text, cmItem.Glyph.GlyphToUIImage(), UIMenuIdentifier.None, default(UIMenuOptions), CreateMenuElements(cmItem.SubItems.Where(i => i != null)));
                }
                var a = UIAction.Create(cmItem.Text, cmItem.Glyph.GlyphToUIImage(), null, _ => InvokeClick(cmItem.Click));
                if (cmItem.Style == MenuItemStyle.Destructive)
                {
                    a.Attributes = UIMenuElementAttributes.Destructive;
                }
                return a;
            }
            else if (item is MenuRadioItem rItem)
            {
                return UIAction.Create(rItem.Text, rItem.IsChecked ? UIImage.GetSystemImage("checkmark") : null, null, _ => InvokeClick(rItem.Click));
            }

            return null;
        }
    }
}

