using System;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

[assembly: AssemblyTitle("Windows 11 Jump List Customizer")]
[assembly: AssemblyDescription("Universal OS-Wide and Per-App Taskbar Jump List Customizer for Windows 11")]
[assembly: AssemblyCompany("James Savoie")]
[assembly: AssemblyProduct("Windows 11 Jump List Customizer")]
[assembly: AssemblyCopyright("Copyright (c) 2026 James Savoie")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]
[assembly: AssemblyInformationalVersion("1.0")]

namespace JumpListCustomizerApp
{
    internal static class Program
    {
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [STAThread]
        private static void Main(string[] args)
        {
            if (args != null && args.Any(a => string.Equals(a, "--background", StringComparison.OrdinalIgnoreCase)))
            {
                BackgroundWatcher.Run();
                return;
            }
            if (args != null && args.Any(a => string.Equals(a, "--install-background", StringComparison.OrdinalIgnoreCase)))
            {
                JumpListService.ResolveConfigPath(AppDomain.CurrentDomain.BaseDirectory);
                JumpListService.EnsureBackgroundWatcher(true);
                return;
            }
            if (args != null && args.Any(a => string.Equals(a, "--stop-background", StringComparison.OrdinalIgnoreCase)))
            {
                JumpListService.EnsureBackgroundWatcher(false);
                return;
            }

            try { SetProcessDPIAware(); } catch { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}
