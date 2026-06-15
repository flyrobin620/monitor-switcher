using System;
using System.Threading;
using System.Windows.Forms;

namespace MonitorSwitcher
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            bool createdNew;
            using (Mutex mutex = new Mutex(true, "MonitorSwitcher_SingleInstance_2D7F", out createdNew))
            {
                if (!createdNew)
                    return; // already running

                NativeMethods.SetProcessDPIAware();
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new TrayContext());

                GC.KeepAlive(mutex);
            }
        }
    }
}
