using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using Vx.Views;

namespace Vx
{
    public interface INativeComponent
    {
        event EventHandler<SizeF> ComponentSizeChanged;
        event EventHandler<bool> MouseOverChanged;
        SizeF ComponentSize { get; }
        VxComponent Component { get; }

        void ChangeView(View view);
    }

    /// <summary>
    /// Optionally implemented by an <see cref="INativeComponent"/> that can be detached from the
    /// display (for example a native view removed from its window). Queued re-renders are held off
    /// while detached, since the native view tree may be mid-teardown, and the host must call
    /// <see cref="VxComponent.RenderPendingChanges"/> when it becomes attached again.
    /// </summary>
    public interface INativeComponentAttachment
    {
        bool IsAttachedToDisplay { get; }
    }
}
