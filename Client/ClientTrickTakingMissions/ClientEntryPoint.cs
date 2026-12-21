using System;

namespace View
{
    /// <summary>Defers XAML resource loading to the protected application startup sequence.</summary>
    internal static class ClientEntryPoint
    {
        [STAThread]
        private static int Main()
        {
            var application = new App();
            return application.Run();
        }
    }
}
