using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using ToolsPortable;

namespace Vx.Views
{
    public abstract class VxComponent : View
    {
        public event EventHandler Rendered;
        private bool _isRenderingPaused;

        protected virtual View Render()
        {
            return null;
        }

        internal bool ApplyParameters(VxComponent source)
        {
            return ApplyParametersFrom(source);
        }

        protected virtual bool ApplyParametersFrom(VxComponent source)
        {
            return false;
        }

        protected static bool ApplyParameter<T>(T currentValue, T newValue, Action<T> apply)
        {
            if (ReferenceEquals(currentValue, newValue) || Equals(currentValue, newValue))
            {
                return false;
            }

            apply(newValue);
            return true;
        }

        public WeakReference<INativeComponent> NativeComponent { get; set; }

        private EventHandler<SizeF> _componentSizeChangedHandler;
        private EventHandler<bool> _mouseOverChangedHandler;

        /// <summary>
        /// Attaches a native host, rebuilding its content when replacing a previous host.
        /// </summary>
        public void InitializeForDisplay(INativeComponent nativeComponent)
        {
            INativeComponent previousComponent = null;
            NativeComponent?.TryGetTarget(out previousComponent);

            if (_hasInitializedForDisplay && ReferenceEquals(previousComponent, nativeComponent))
            {
                return;
            }

            if (previousComponent != null)
            {
                previousComponent.ComponentSizeChanged -= _componentSizeChangedHandler;
                previousComponent.MouseOverChanged -= _mouseOverChangedHandler;
            }

            NativeComponent = new WeakReference<INativeComponent>(nativeComponent);
            RenderedContent = null;
            _prevSize = SizeF.Empty;
            lock (this)
            {
                _dirty = true;
            }

            _componentSizeChangedHandler = new WeakEventHandler<SizeF>(NativeComponent_ComponentSizeChanged).Handler;
            _mouseOverChangedHandler = new WeakEventHandler<bool>(NativeComponent_MouseOverChanged).Handler;
            nativeComponent.ComponentSizeChanged += _componentSizeChangedHandler;
            nativeComponent.MouseOverChanged += _mouseOverChangedHandler;

            InitializeForDisplayInternal();
        }

        /// <summary>
        /// Extending components can override this to true if they'd like to lazy postpone rendering till the Size is present.
        /// </summary>
        public virtual bool DelayFirstRenderTillSizePresent => false;

        private bool _hasInitializedForDisplay;
        private void InitializeForDisplayInternal()
        {
            //if (IsDependentOnBindingContext && BindingContext == null)
            //{
            //    return;
            //}

            if (_hasInitializedForDisplay)
            {
                RenderActual();
                return;
            }

            _hasInitializedForDisplay = true;

            Theme.ThemeChanged += new WeakEventHandler(Theme_ThemeChanged).Handler;

            Initialize();

            //if (IsRootComponent && _additionalComponentsToInitialize != null)
            //{
            //    foreach (var c in _additionalComponentsToInitialize)
            //    {
            //        c.InitializeForDisplay();
            //    }

            //    _additionalComponentsToInitialize = null;
            //}

            //var renderedContentContainer = PrepRenderedContentContainer();
            //if (renderedContentContainer != null)
            //{
            //    base.Content = renderedContentContainer;
            //}

            SubscribeToProperties();

            RenderActual();

            EnableHotReload();
        }

        private void Theme_ThemeChanged(object sender, EventArgs e)
        {
            MarkDirty();
        }

        private void NativeComponent_MouseOverChanged(object sender, bool e)
        {
            OnMouseOverChanged(e);
        }

        private void NativeComponent_ThemeChanged(object sender, EventArgs e)
        {
            MarkDirty();
        }

        private SizeF _prevSize;
        private void NativeComponent_ComponentSizeChanged(object sender, SizeF e)
        {
            if (SubscribeToWidthBreakpoints != null)
            {
                foreach (var b in SubscribeToWidthBreakpoints)
                {
                    if (e.Width >= b && _prevSize.Width < b)
                    {
                        MarkDirty();
                    }

                    else if (e.Width < b && _prevSize.Width >= b)
                    {
                        MarkDirty();
                    }
                }
            }

            OnSizeChanged(e, _prevSize);
            _prevSize = e;
        }

        private void EnableHotReload()
        {
#if DEBUG
            // Enable hot reload by refreshing every second since we can't subscribe to MetadataUpdateHandler yet
            if (System.Diagnostics.Debugger.IsAttached && VxPlatform.Current == Platform.Uwp)
            {
                // Use a WeakReference to avoid preventing GC of this component
                var weakThis = new WeakReference<VxComponent>(this);
                Func<Task> loop = async () =>
                {
                    try
                    {
                        while (true)
                        {
                            await Task.Delay(1000);

                            if (weakThis.TryGetTarget(out var component))
                            {
                                component.MarkDirty();
                            }
                            else
                            {
                                break;
                            }
                        }
                    }
                    catch { }
                };
                loop();
            }
#endif
        }

        /// <summary>
        /// This is called only once, before Render is called, and only called when the component is actually going to be displayed (not called for the virtual components that will be discarded). No need to call base.Initialize().
        /// </summary>
        protected virtual void Initialize()
        {
            // Nothing
        }

        private HashSet<VxState> _trackedStates = new HashSet<VxState>();

        internal void TrackState(VxState state)
        {
            if (_trackedStates.Add(state))
            {
                state.ValueChanged += State_ValueChanged;
            }
        }

        private void UnsubscribeFromStates()
        {
            foreach (var state in _trackedStates)
            {
                state.ValueChanged -= State_ValueChanged;
            }
            _trackedStates.Clear();
        }

        private void State_ValueChanged(object sender, EventArgs e)
        {
            MarkDirty();
        }

        private PropertyChangedEventHandler _propertyValuePropertyChangedHandler;

        private void SubscribeToProperties()
        {
            _propertyValuePropertyChangedHandler = new WeakEventHandler<PropertyChangedEventArgs>(PropertyValue_PropertyChanged).Handler;

            if (_subscribed != null)
            {
                foreach (INotifyPropertyChanged propertyValue in _subscribed)
                {
                    SubscribeToPropertyValue(propertyValue);
                }
            }

            RegisterPropertySubscriptions();
        }

        protected virtual void RegisterPropertySubscriptions()
        {
        }

        private void UnsubscribeFromProperties()
        {
            if (_propertyValuePropertyChangedHandler == null)
            {
                return;
            }

            if (_subscribed != null)
            {
                foreach (INotifyPropertyChanged propertyValue in _subscribed)
                {
                    UnsubscribeToPropertyValue(propertyValue);
                }
            }

            _subscribed = null;
        }

        private void UnsubscribeFromCollections()
        {
            if (_subscribedCollections != null)
            {
                foreach (var col in _subscribedCollections)
                {
                    col.CollectionChanged -= _collectionChangedHandler;
                }

                _subscribedCollections = null;
            }

            if (_subscribedCollectionsStrong != null)
            {
                foreach (var col in _subscribedCollectionsStrong.Values)
                {
                    col.CollectionChanged -= _collectionChangedHandler;
                }

                _subscribedCollectionsStrong = null;
            }
        }

        private void SubscribeToPropertyValue(INotifyPropertyChanged propertyValue)
        {
            propertyValue.PropertyChanged += _propertyValuePropertyChangedHandler;
        }

        private void UnsubscribeToPropertyValue(INotifyPropertyChanged propertyValue)
        {
            propertyValue.PropertyChanged -= _propertyValuePropertyChangedHandler;
        }

        private void PropertyValue_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            MarkDirty();
        }

        private WeakReferenceList<INotifyPropertyChanged> _subscribed;
        protected void Subscribe(INotifyPropertyChanged obj)
        {
            if (_subscribed == null)
            {
                _subscribed = new WeakReferenceList<INotifyPropertyChanged>();
            }

            if (!_subscribed.Contains(obj))
            {
                if (_propertyValuePropertyChangedHandler != null)
                {
                    SubscribeToPropertyValue(obj);
                }
                _subscribed.Add(obj);
            }
        }

        protected void Unsubscribe(INotifyPropertyChanged obj)
        {
            if (obj != null)
            {
                UnsubscribeToPropertyValue(obj);
                _subscribed?.Remove(obj);
            }
        }

        private WeakReferenceList<INotifyCollectionChanged> _subscribedCollections;
        private NotifyCollectionChangedEventHandler _collectionChangedHandler;
        protected void SubscribeToCollection(INotifyCollectionChanged col)
        {
            if (_subscribedCollections == null)
            {
                _subscribedCollections = new WeakReferenceList<INotifyCollectionChanged>();
            }

            if (_collectionChangedHandler == null)
            {
                _collectionChangedHandler = new WeakEventHandler<NotifyCollectionChangedEventArgs>(Collection_CollectionChanged).Handler;
            }

            if (!_subscribedCollections.Contains(col))
            {
                col.CollectionChanged += _collectionChangedHandler;
                _subscribedCollections.Add(col);
            }
        }

        protected void UnsubscribeFromCollection(INotifyCollectionChanged col)
        {
            if (col == null)
            {
                return;
            }

            if (_subscribedCollections == null || _collectionChangedHandler == null || !_subscribedCollections.Contains(col))
            {
                return;
            }

            col.CollectionChanged -= _collectionChangedHandler;
            _subscribedCollections.Remove(col);
        }

        private Dictionary<string, INotifyCollectionChanged> _subscribedCollectionsStrong;

        /// <summary>
        /// Holds a strong reference and will also clear listening to the previous collection
        /// </summary>
        /// <param name="col"></param>
        /// <param name="prev"></param>
        protected void SubscribeToCollectionStrong(INotifyCollectionChanged col, string key)
        {
            if (_subscribedCollectionsStrong == null)
            {
                _subscribedCollectionsStrong = new Dictionary<string, INotifyCollectionChanged>();
            }

            if (_collectionChangedHandler == null)
            {
                _collectionChangedHandler = new WeakEventHandler<NotifyCollectionChangedEventArgs>(Collection_CollectionChanged).Handler;
            }

            if (_subscribedCollectionsStrong.TryGetValue(key, out INotifyCollectionChanged existing))
            {
                if (existing == col)
                {
                    return;
                }

                existing.CollectionChanged -= _collectionChangedHandler;
            }

            _subscribedCollectionsStrong[key] = col;
            col.CollectionChanged += _collectionChangedHandler;
        }

        private void Collection_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            MarkDirty();
        }

        private bool _dirty = true;

        /// <summary>
        /// Marks this component for re-render on next UI cycle
        /// </summary>
        protected void MarkDirty()
        {
            lock (this)
            {
                if (_dirty)
                {
                    return;
                }

                _dirty = true;
            }

            if (_isRenderingPaused)
            {
                return;
            }

            PortableDispatcher.GetCurrentDispatcher().Run(RenderActualIfHostAttached);
        }

        private void RenderActualIfHostAttached()
        {
            if (NativeComponent != null
                && NativeComponent.TryGetTarget(out INativeComponent host)
                && host is INativeComponentAttachment attachment
                && !attachment.IsAttachedToDisplay)
            {
                // Stays dirty, and the host calls RenderPendingChanges once it's attached again
                return;
            }

            RenderActual();
        }

        /// <summary>
        /// Renders now if changes were held off while the host was detached from the display.
        /// </summary>
        public void RenderPendingChanges()
        {
            if (_dirty)
            {
                RenderOnDemand();
            }
        }

        internal void MarkInternalComponentDirty()
        {
            MarkDirty();
        }

        /// <summary>
        /// Should only be called in rare cases where you need the update to happen immediately
        /// </summary>
        public void RenderOnDemand()
        {
            if (_hasInitializedForDisplay)
            {
                RenderActual();
            }
        }

        private void RenderActual()
        {
            INativeComponent nativeComponent;
            if (NativeComponent == null || !NativeComponent.TryGetTarget(out nativeComponent))
            {
                Detach();
                return;
            }

            if (_isRenderingPaused)
            {
                return;
            }

            var now = DateTime.Now;

            View newView;
            VxState.RenderingComponent = this;
            try
            {
                newView = Render();
            }
            finally
            {
                VxState.RenderingComponent = null;
            }
            View oldView = RenderedContent;

            try
            {
                if (oldView == null || newView == null || oldView.GetType() != newView.GetType())
                {
                    RenderedContent = newView;
                    nativeComponent.ChangeView(newView);
                }

                else
                {
                    // Transfer over the properties
                    oldView.NativeView.Apply(newView);

#if DEBUG
                    if (newView.NativeView == null)
                    {
                        System.Diagnostics.Debugger.Break();
                    }
#endif
                }
            }

            catch (ObjectDisposedException)
            {
                if (VxPlatform.Current == Platform.Android)
                {
                    // Only Android should be throwing this and should be needing to detach
                    Detach();
                }
                else
                {
                    throw;
                }
            }

            lock (this)
            {
                _dirty = false;
            }

            Rendered?.Invoke(this, null);
            //LastMillisecondsToRender = (DateTime.Now - now).Milliseconds;
        }

        protected virtual void Detach()
        {
            _hasInitializedForDisplay = false;
            UnsubscribeFromStates();
            UnsubscribeFromProperties();
            UnsubscribeFromCollections();
        }

        private View RenderedContent { get; set; }

        private Dictionary<string, object> _states = new Dictionary<string, object>();

        protected T GetState<T>(T defaultValue = default(T), [CallerMemberName]string stateName = null)
        {
            if (_states.TryGetValue(stateName, out object stateValue) && stateValue is T)
            {
                return (T)stateValue;
            }
            else
            {
                return defaultValue;
            }
        }

        protected void SetState<T>(T value, [CallerMemberName]string stateName = null)
        {
            bool changed = false;

            if (_states.TryGetValue(stateName, out object stateValue))
            {
                changed = !object.Equals(value, stateValue);
            }
            else
            {
                changed = true;
            }

            _states[stateName] = value;

            if (changed)
            {
                MarkDirty();
            }
        }

        /// <summary>
        /// To observe size, override <see cref="OnSizeChanged(SizeF)"/>.
        /// </summary>
        public SizeF Size
        {
            get
            {
               INativeComponent nativeComponent;
                if (NativeComponent != null && NativeComponent.TryGetTarget(out nativeComponent))
                {
                    return nativeComponent.ComponentSize;
                }
                else
                {
                    return SizeF.Empty;
                }
            }

        }

        /// <summary>
        /// To use this, override <see cref="SubscribeToMouseEvents"/>.
        /// </summary>
        public VxState<bool> IsMouseOver = new VxState<bool>(false);

        public VxState<bool> IsMouseDown = new VxState<bool>(false);

        /// <summary>
        /// Components can override this to react to mouse over changes
        /// </summary>
        public virtual bool SubscribeToMouseEvents => false;

        /// <summary>
        /// Components can override this to react to when a breakpoint is hit. Note that a breakpoint of 600 will trigger when going from 599 to 600, or when going from 600 to 599. Your rendering logic should use if >= 600.
        /// </summary>
        public virtual IEnumerable<float> SubscribeToWidthBreakpoints => null;

        /// <summary>
        /// Components can override this to create adaptive UI, choosing to mark dirty at different sizes
        /// </summary>
        /// <param name="size"></param>
        protected virtual void OnSizeChanged(SizeF size, SizeF previousSize)
        {
            // Nothing here
        }

        /// <summary>
        /// Must override <see cref="SubscribeToMouseEvents"/> to true to use this. Components can override this to react to mouse over, but must mark dirty if a render change is desired.
        /// </summary>
        /// <param name="isMouseOver"></param>
        protected virtual void OnMouseOverChanged(bool isMouseOver)
        {
            // Nothing here
        }

        /// <summary>
        /// Host apps should call this when the view does not need to update (app is minimized, navigating away from page, etc).
        /// </summary>
        public void PauseRendering()
        {
            _isRenderingPaused = true;
        }

        /// <summary>
        /// Host apps should call this if they previously called PauseRendering, and now need to show UI updates. This will also trigger a render if there were any MarkDirty calls while rendering was paused.
        /// </summary>
        public void ResumeRendering()
        {
            if (_isRenderingPaused)
            {
                _isRenderingPaused = false;

                if (_dirty)
                {
                    RenderOnDemand();
                }
            }
        }
    }
}
