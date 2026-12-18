using Microsoft.UI.Xaml.Controls;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Vx.Views;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Markup;

namespace Vx.Uwp.Views
{
    public partial class UwpDataTemplateView : ContentControl
    {
        public UwpDataTemplateView()
        {
            HorizontalContentAlignment = Windows.UI.Xaml.HorizontalAlignment.Stretch;
        }

        public static DataTemplate GetDataTemplate(string elementWithTemplateName)
        {
            var dataTemplateString =
@"<DataTemplate
    xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
    xmlns:local=""using:Vx.Uwp.Views"">
    <local:UwpDataTemplateView Data=""{Binding}"" ItemTemplate=""{Binding DataContext, ElementName=" + elementWithTemplateName + @"}""/>
</DataTemplate>";

            return XamlReader.Load(dataTemplateString) as DataTemplate;
        }

        public static DataTemplate GetDataTemplateWithVerticalContentStretch(string elementWithTemplateName)
        {
            var dataTemplateString =
@"<DataTemplate
    xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
    xmlns:local=""using:Vx.Uwp.Views"">
    <local:UwpDataTemplateView Data=""{Binding}"" ItemTemplate=""{Binding DataContext, ElementName=" + elementWithTemplateName + @"}"" VerticalContentAlignment=""Stretch""/>
</DataTemplate>";

            return XamlReader.Load(dataTemplateString) as DataTemplate;
        }

        private DataTemplateHelper.VxDataTemplateComponent _component = new DataTemplateHelper.VxDataTemplateComponent();

        public object Data
        {
            get { return (object)GetValue(DataProperty); }
            set { SetValue(DataProperty, value); }
        }

        // Using a DependencyProperty as the backing store for Data.  This enables animation, styling, binding, etc...
        public static readonly DependencyProperty DataProperty =
            DependencyProperty.Register("Data", typeof(object), typeof(UwpDataTemplateView), new PropertyMetadata(null, OnDataChanged));

        private static void OnDataChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
        {
            (sender as UwpDataTemplateView).OnDataChanged();
        }

        private void OnDataChanged()
        {
            _component.Data = Data;
            RenderIfNeeded();
        }

        public Func<object, Vx.Views.View> ItemTemplate
        {
            get { return (Func<object, Vx.Views.View>)GetValue(ItemTemplateProperty); }
            set { SetValue(ItemTemplateProperty, value); }
        }

        // Using a DependencyProperty as the backing store for ItemTemplate.  This enables animation, styling, binding, etc...
        public static readonly DependencyProperty ItemTemplateProperty =
            DependencyProperty.Register("ItemTemplate", typeof(Func<object, Vx.Views.View>), typeof(UwpDataTemplateView), new PropertyMetadata(null, OnItemTemplateChanged));


        private static void OnItemTemplateChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
        {
            (sender as UwpDataTemplateView).OnItemTemplateChanged();
        }

        private void OnItemTemplateChanged()
        {
            _component.Template = ItemTemplate;
            RenderIfNeeded();
        }

        private void RenderIfNeeded()
        {
            if (Content == null && ItemTemplate != null && Data != null)
            {
                Content = _component.Render();
            }
            else
            {
                if (ItemTemplate == null)
                    System.Diagnostics.Debug.WriteLine("ItemTemplate null");
                if (Data == null)
                    System.Diagnostics.Debug.WriteLine("Data null");
            }
        }



        public partial class Factory : ElementFactory
        {
            private readonly Func<object, View> _vxItemTemplate;
            private readonly Stack<UwpDataTemplateView> _recyclePool = [];
            public Factory(Func<object, View> vxItemTemplate)
            {
                _vxItemTemplate = vxItemTemplate;
            }

            protected override UIElement GetElementCore(Microsoft.UI.Xaml.Controls.ElementFactoryGetArgs args)
            {
                UwpDataTemplateView dtv;

                if (_recyclePool.Any())
                {
                    dtv = _recyclePool.Pop();
                }
                else
                {
                    dtv = new UwpDataTemplateView
                    {
                        ItemTemplate = _vxItemTemplate
                    };
                }

                dtv.Data = args.Data;
                return dtv;
            }

            protected override void RecycleElementCore(Microsoft.UI.Xaml.Controls.ElementFactoryRecycleArgs args)
            {
                if (args.Element is UwpDataTemplateView dtv)
                {
                    _recyclePool.Push(dtv);
                }
            }
        }
    }
}
