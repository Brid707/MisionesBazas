using System;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;

namespace Client.View.Tests
{
    /// <summary>Loads one element in a hidden native window until the host is disposed.</summary>
    internal sealed class ElementHost : IDisposable
    {
        private const int HiddenWindowStyle = 0;
        private const string HostName = "ElementTestHost";

        private readonly HwndSource _source;

        public ElementHost(FrameworkElement element)
        {
            var parameters = new HwndSourceParameters(HostName) { WindowStyle = HiddenWindowStyle };
            _source = new HwndSource(parameters) { RootVisual = element };
            element.Dispatcher.Invoke(new Action(element.UpdateLayout), DispatcherPriority.ApplicationIdle);
        }

        public void Dispose()
        {
            _source.Dispose();
        }
    }
}
