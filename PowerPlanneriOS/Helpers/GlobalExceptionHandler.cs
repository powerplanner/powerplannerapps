using ObjCRuntime;
using PowerPlannerAppDataLibrary.Extensions;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PowerPlanneriOS.Helpers
{
    /// <summary>
    /// Logs unhandled exceptions to telemetry. Exceptions thrown from async void methods (and other work posted to the
    /// UI thread's SynchronizationContext) are swallowed instead of crashing the app. Exceptions thrown synchronously from
    /// native callbacks (like UIAction handlers or layout overrides) can only be logged, since iOS will still abort the process.
    /// </summary>
    public static class GlobalExceptionHandler
    {
        private static bool _installed;

        /// <summary>
        /// Must be called on the main thread, after <see cref="TelemetryExtension.Current"/> has been assigned.
        /// </summary>
        public static void Install()
        {
            if (_installed)
            {
                return;
            }
            _installed = true;

            // Fatal, cannot be prevented, but we can log it before the process dies
            AppDomain.CurrentDomain.UnhandledException += (sender, e) =>
            {
                if (e.ExceptionObject is Exception ex)
                {
                    Report(ex, "UnhandledException_AppDomain", flush: e.IsTerminating);
                }
            };

            // Fatal when thrown by native callbacks, so log before the process aborts
            Runtime.MarshalManagedException += (sender, e) =>
            {
                Report(e.Exception, "UnhandledException_MarshalManaged", flush: true);
            };

            // Exceptions from context menu generation/clicks are thrown from native callbacks, so they're caught at that boundary
            Vx.iOS.VxiOSContextMenu.ExceptionHandler = ex => Report(ex, "UnhandledException_ContextMenu");

            // Not fatal by default, but we want to know about them
            TaskScheduler.UnobservedTaskException += (sender, e) =>
            {
                Report(e.Exception, "UnhandledException_UnobservedTask");
                e.SetObserved();
            };

            // async void exceptions get re-thrown by posting to the captured SynchronizationContext,
            // so by wrapping it, we can catch them
            var current = SynchronizationContext.Current;
            if (current != null && !(current is SafeSynchronizationContext))
            {
                SynchronizationContext.SetSynchronizationContext(new SafeSynchronizationContext(current));
            }
        }

        private static void Report(Exception ex, string exceptionName, bool flush = false)
        {
            try
            {
                TelemetryExtension.Current?.TrackException(ex, exceptionName);

                if (flush)
                {
                    TelemetryExtension.Current?.SuspendingApp();
                }
            }
            catch { }
        }

        private class SafeSynchronizationContext : SynchronizationContext
        {
            private readonly SynchronizationContext _inner;

            public SafeSynchronizationContext(SynchronizationContext inner)
            {
                _inner = inner;
            }

            public override void Post(SendOrPostCallback d, object state)
            {
                _inner.Post(s =>
                {
                    try
                    {
                        d(s);
                    }
                    catch (Exception ex)
                    {
                        Report(ex, "UnhandledException_SynchronizationContext");
                    }
                }, state);
            }

            public override void Send(SendOrPostCallback d, object state)
            {
                _inner.Send(d, state);
            }

            public override void OperationStarted()
            {
                _inner.OperationStarted();
            }

            public override void OperationCompleted()
            {
                _inner.OperationCompleted();
            }

            public override SynchronizationContext CreateCopy()
            {
                return new SafeSynchronizationContext(_inner.CreateCopy());
            }
        }
    }
}
