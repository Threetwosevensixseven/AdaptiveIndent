using System;
using System.Globalization;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;
using Microsoft.VisualStudio.Threading;

namespace AdaptiveIndent.Editor
{
    /// <summary>
    /// Writes diagnostics to an "Adaptive Indent" pane in the Output window, so that a
    /// file detected differently than expected can be explained rather than guessed at.
    /// Off by default; enabled from the options page.
    /// </summary>
    internal static class OutputLog
    {
        private static readonly Guid _paneGuid = new Guid("4FCA683F-288D-4646-B1DA-D4A7B43772EB");
        private static readonly object _gate = new object();

        private static IVsOutputWindowPane _pane;

        /// <summary>
        /// Queues a line for the Output window. Returns immediately; the write happens on
        /// the UI thread. Failures are swallowed -- logging must never disturb an edit.
        /// </summary>
        public static void Write(string message)
        {
            if (string.IsNullOrEmpty(message))
            {
                return;
            }

            try
            {
                string line = string.Format(
                    CultureInfo.CurrentCulture,
                    "[{0:HH:mm:ss}] {1}{2}",
                    DateTime.Now,
                    message,
                    Environment.NewLine);

                JoinableTask task = ThreadHelper.JoinableTaskFactory.RunAsync(async delegate
                {
                    try
                    {
                        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
                        WriteOnUiThread(line);
                    }
                    catch (Exception)
                    {
                        // Diagnostics are best-effort by design.
                    }
                });

                GC.KeepAlive(task);
            }
            catch (Exception)
            {
                // Scheduling the write can fail during shutdown. Still best-effort.
            }
        }

        private static void WriteOnUiThread(string line)
        {
            ThreadHelper.ThrowIfNotOnUIThread();

            IVsOutputWindowPane pane = EnsurePane();
            if (pane == null)
            {
                return;
            }

            // OutputString is banned by the SDK's analyzer; OutputStringThreadSafe is the
            // replacement it names, and it pumps more conservatively.
            pane.OutputStringThreadSafe(line);
        }

        private static IVsOutputWindowPane EnsurePane()
        {
            ThreadHelper.ThrowIfNotOnUIThread();

            lock (_gate)
            {
                if (_pane != null)
                {
                    return _pane;
                }

                IVsOutputWindow outputWindow = Package.GetGlobalService(typeof(SVsOutputWindow)) as IVsOutputWindow;
                if (outputWindow == null)
                {
                    return null;
                }

                Guid paneGuid = _paneGuid;

                // visible: 1, clearWithSolution: 0 -- the pane should survive a solution switch.
                outputWindow.CreatePane(ref paneGuid, "Adaptive Indent", 1, 0);

                IVsOutputWindowPane pane;
                if (outputWindow.GetPane(ref paneGuid, out pane) != Microsoft.VisualStudio.VSConstants.S_OK)
                {
                    return null;
                }

                _pane = pane;
                return _pane;
            }
        }
    }
}
