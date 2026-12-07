using System;
using Avalonia.Threading;
using Xilium.CefGlue.Common.Handlers;

namespace Xilium.CefGlue.Avalonia
{
    /// <summary>
    /// Runs CEF's message loop work on Avalonia's UI thread when CEF asks for it (external message pump).
    /// (Slate Companion: a DispatcherTimer instead of the original ReactiveUI scheduler, so no ReactiveUI dependency.)
    /// </summary>
    public class AvaloniaBrowserProcessHandler : BrowserProcessHandler
    {
        private DispatcherTimer _timer;

        protected override void OnScheduleMessagePumpWork(long delayMs)
        {
            Dispatcher.UIThread.Post(() =>
            {
                _timer?.Stop();
                if (delayMs <= 0)
                {
                    CefRuntime.DoMessageLoopWork();
                    return;
                }
                _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(Math.Min(delayMs, 1000)) };
                _timer.Tick += (_, _) => { _timer.Stop(); CefRuntime.DoMessageLoopWork(); };
                _timer.Start();
            });
        }
    }
}
