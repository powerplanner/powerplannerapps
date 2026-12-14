using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Drawing;
using Vx.Views;

namespace Vx.Test
{
    [TestClass]
    public class VxComponentTests
    {
        [TestMethod]
        public void ReplacingCollectedHostRendersCurrentState()
        {
            var component = new TestComponent();
            var original = new TestHost(component);
            component.InitializeForDisplay(original);
            component.Text = "Updated";
            component.NativeComponent.SetTarget(null);

            var replacement = new TestHost(component);
            component.InitializeForDisplay(replacement);

            Assert.AreEqual("Updated", replacement.Text);
            Assert.AreEqual(1, component.InitializeCount);
            Assert.AreEqual("Initial", original.Text);

            component.Text = "Updated again";
            component.RenderOnDemand();

            Assert.AreEqual("Updated again", replacement.Text);
            Assert.AreEqual("Initial", original.Text);
        }

        [TestMethod]
        public void ReplacingLiveHostMovesEventSubscriptions()
        {
            var component = new TestComponent();
            var original = new TestHost(component);
            component.InitializeForDisplay(original);

            var replacement = new TestHost(component);
            component.InitializeForDisplay(replacement);
            original.RaiseEvents();

            Assert.AreEqual(0, component.SizeChangedCount);
            Assert.AreEqual(0, component.MouseOverChangedCount);

            replacement.RaiseEvents();

            Assert.AreEqual(1, component.SizeChangedCount);
            Assert.AreEqual(1, component.MouseOverChangedCount);
            Assert.AreEqual("Initial", replacement.Text);
            Assert.AreEqual(1, component.InitializeCount);
        }

        [TestMethod]
        public void InitializingSameHostDoesNotDuplicateSubscriptionsOrRender()
        {
            var component = new TestComponent();
            var host = new TestHost(component);
            component.InitializeForDisplay(host);
            component.InitializeForDisplay(host);
            host.RaiseEvents();

            Assert.AreEqual(1, component.InitializeCount);
            Assert.AreEqual(1, component.RenderCount);
            Assert.AreEqual(1, component.SizeChangedCount);
            Assert.AreEqual(1, component.MouseOverChangedCount);
        }

        [TestMethod]
        public void ReplacingHostWhilePausedRendersOnResume()
        {
            var component = new TestComponent();
            var original = new TestHost(component);
            component.InitializeForDisplay(original);
            component.PauseRendering();
            component.Text = "Updated";

            var replacement = new TestHost(component);
            component.InitializeForDisplay(replacement);

            Assert.IsNull(replacement.Text);

            component.ResumeRendering();

            Assert.AreEqual("Updated", replacement.Text);
            Assert.AreEqual(1, component.InitializeCount);
            Assert.AreEqual("Initial", original.Text);
        }

        [TestMethod]
        public void ReattachingAfterDetachCreatesFreshContent()
        {
            var component = new TestComponent();
            var original = new TestHost(component);
            component.InitializeForDisplay(original);
            component.NativeComponent.SetTarget(null);
            component.RenderOnDemand();

            var replacement = new TestHost(component);
            component.InitializeForDisplay(replacement);

            Assert.AreEqual("Initial", replacement.Text);
            Assert.AreEqual("Initial", original.Text);
        }

        private class TestComponent : VxComponent
        {
            public string Text { get; set; }
            public int InitializeCount { get; private set; }
            public int RenderCount { get; private set; }
            public int SizeChangedCount { get; private set; }
            public int MouseOverChangedCount { get; private set; }

            protected override void Initialize()
            {
                InitializeCount++;
                Text = "Initial";
            }

            protected override View Render()
            {
                RenderCount++;
                return new TestView { Text = Text };
            }

            protected override void OnSizeChanged(SizeF size, SizeF previousSize)
            {
                SizeChangedCount++;
            }

            protected override void OnMouseOverChanged(bool isMouseOver)
            {
                MouseOverChangedCount++;
            }
        }

        private class TestView : View
        {
            public string Text { get; set; }
        }

        private class TestHost : INativeComponent
        {
            public TestHost(VxComponent component)
            {
                Component = component;
            }

            public event EventHandler<SizeF> ComponentSizeChanged;
            public event EventHandler<bool> MouseOverChanged;
            public SizeF ComponentSize => new SizeF(640, 480);
            public VxComponent Component { get; }
            public string Text { get; private set; }

            public void ChangeView(View view)
            {
                view.SetNativeView(new TestNativeView(this));
            }

            public void RaiseEvents()
            {
                ComponentSizeChanged?.Invoke(this, ComponentSize);
                MouseOverChanged?.Invoke(this, true);
            }

            private class TestNativeView : NativeView
            {
                private readonly TestHost _host;

                public TestNativeView(TestHost host)
                {
                    _host = host;
                }

                protected override void ApplyProperties(View oldView, View newView)
                {
                    _host.Text = ((TestView)newView).Text;
                }
            }
        }
    }
}
