using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using ToolsPortable;

namespace Vx.Views
{
    public class ListView : View
    {
        /// <summary>
        /// This will only change if the object reference itself changes. If you add an item to the list, it won't be reflected.
        /// </summary>
        public IEnumerable Items { get; set; }

        public Func<object, View> ItemTemplate { get; set; }

        public Action<object> ItemClicked { get; set; }

        public Thickness Padding { get; set; }

        public Color BackgroundColor { get; set; }
    }

    /// <summary>
    /// A list view that optionally displays items in columns if there's sufficient width. The start of each column is signified by an item in the Items list implementing the <see cref="ICollapsibleHeader"/> interface. Items are otherwise displayed normally, with no special behavior... the interface simply indicates that it's another "group" that can be displayed. For example, if there's 4 groups, and the list is wide enough to display 2 columns, then the first 2 groups will be displayed in the first row in column 1 and 2, and the next 2 groups will be displayed in a separate row below the tallest column in columns 1 and 2, etc. If the list is not wide enough to display multiple columns, then all items will be displayed in a single column as normal.
    /// </summary>
    public class ListViewWithColumns : ListView
    {
        /// <summary>
        /// Minimum width of a column, excluding list padding. Must be finite and positive.
        /// UWP virtualizes both rows of groups and the individual items within each group.
        /// </summary>
        public float MinColumnWidth { get; set; } = 300;
    }
}
