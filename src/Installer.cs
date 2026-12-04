using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Jump List Customizer Setup")]
[assembly: AssemblyDescription("Installer for Windows 11 Jump List Customizer v1.0")]
[assembly: AssemblyCompany("James Savoie")]
[assembly: AssemblyProduct("Windows 11 Jump List Customizer")]
[assembly: AssemblyCopyright("Copyright (c) 2026 James Savoie")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]
[assembly: AssemblyInformationalVersion("1.0")]

namespace JumpListCustomizerApp
{
    internal static class ShortcutHelper
    {
        [ComImport, Guid("00021401-0000-0000-C000-000000000046")]
        private class ShellLink { }

        [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("000214F9-0000-0000-C000-000000000046")]
        private interface IShellLinkW
        {
            void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszFile, int cchMaxPath, IntPtr pfd, int fFlags);
            void GetIDList(out IntPtr ppidl);
            void SetIDList(IntPtr pidl);
            void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszName, int cchMaxName);
            void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string pszName);
            void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszDir, int cchMaxPath);
            void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string pszDir);
            void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszArgs, int cchMaxPath);
            void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string pszArgs);
            void GetHotkey(out short pwHotkey);
            void SetHotkey(short wHotkey);
            void GetShowCmd(out int piShowCmd);
            void SetShowCmd(int iShowCmd);
            void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszIconPath, int cchIconPath, out int piIcon);
            void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string pszIconPath, int iIcon);
            void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string pszPathRel, int dwReserved);
            void Resolve(IntPtr hwnd, int fFlags);
            void SetPath([MarshalAs(UnmanagedType.LPWStr)] string pszFile);
        }

        public static void CreateShortcut(string shortcutPath, string targetExe, string description)
        {
            var link = new ShellLink();
            try
            {
                var sl = (IShellLinkW)link;
                sl.SetPath(targetExe);
                sl.SetWorkingDirectory(Path.GetDirectoryName(targetExe));
                sl.SetDescription(description);
                sl.SetIconLocation(targetExe, 0);
                ((IPersistFile)link).Save(shortcutPath, false);
            }
            finally
            {
                Marshal.ReleaseComObject(link);
            }
        }
    }

    internal static class InstallEngine
    {
        public const string AppName = "Jump List Customizer";
        public const string DisplayName = "Windows 11 Jump List Customizer";
        public const string AppVersion = "1.0.0";
        public const string UninstallRegPath = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\JumpListCustomizer";
        public const string RunStartupKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        public const string StartupValueName = "JumpListCustomizer";

        public static string DefaultInstallDir
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "JumpListCustomizer");
            }
        }

        public static string StartMenuShortcutPath
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.Programs),
                    AppName + ".lnk"
                );
            }
        }

        public static string DesktopShortcutPath
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                    AppName + ".lnk"
                );
            }
        }

        public static string AppDataSettingsDir
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "JumpListCustomizer");
            }
        }

        public static void StopRunningApp()
        {
            try
            {
                EventWaitHandle stopEvt;
                if (EventWaitHandle.TryOpenExisting(@"Local\JumpListCustomizer_StopSignal", out stopEvt))
                {
                    stopEvt.Set();
                    stopEvt.Dispose();
                    Thread.Sleep(350);
                }
            }
            catch { }

            foreach (var p in Process.GetProcessesByName("JumpListCustomizer"))
            {
                try
                {
                    if (!p.HasExited)
                    {
                        p.CloseMainWindow();
                        if (!p.WaitForExit(1000))
                        {
                            p.Kill();
                            p.WaitForExit(1000);
                        }
                    }
                }
                catch { }
            }
        }

        public static void Install(string installDir, bool createStartMenu, bool createDesktop, bool enableWatcher, bool launchAfter)
        {
            StopRunningApp();

            if (!Directory.Exists(installDir))
                Directory.CreateDirectory(installDir);

            string targetExe = Path.Combine(installDir, "JumpListCustomizer.exe");
            string uninstallerExe = Path.Combine(installDir, "Uninstall.exe");

            // Extract embedded JumpListCustomizer.exe payload
            var asm = Assembly.GetExecutingAssembly();
            using (var resStream = asm.GetManifestResourceStream("JumpListCustomizer.exe"))
            {
                if (resStream == null)
                    throw new InvalidOperationException("Embedded application payload (JumpListCustomizer.exe) was not found.");

                using (var fs = File.Create(targetExe))
                {
                    resStream.CopyTo(fs);
                }
            }

            // Copy this setup executable as Uninstall.exe
            string selfPath = Application.ExecutablePath;
            if (!string.Equals(Path.GetFullPath(selfPath), Path.GetFullPath(uninstallerExe), StringComparison.OrdinalIgnoreCase))
            {
                File.Copy(selfPath, uninstallerExe, true);
            }

            // Create shortcuts
            if (createStartMenu)
            {
                ShortcutHelper.CreateShortcut(StartMenuShortcutPath, targetExe, "Customize Windows 11 Taskbar Jump Lists");
            }
            if (createDesktop)
            {
                ShortcutHelper.CreateShortcut(DesktopShortcutPath, targetExe, "Customize Windows 11 Taskbar Jump Lists");
            }

            // Register in Windows Settings > Apps > Installed apps (per-user, no UAC needed)
            using (var key = Registry.CurrentUser.CreateSubKey(UninstallRegPath))
            {
                if (key != null)
                {
                    key.SetValue("DisplayName", DisplayName, RegistryValueKind.String);
                    key.SetValue("DisplayVersion", AppVersion, RegistryValueKind.String);
                    key.SetValue("Publisher", "James Savoie", RegistryValueKind.String);
                    key.SetValue("DisplayIcon", targetExe + ",0", RegistryValueKind.String);
                    key.SetValue("InstallLocation", installDir, RegistryValueKind.String);
                    key.SetValue("UninstallString", "\"" + uninstallerExe + "\" --uninstall", RegistryValueKind.String);
                    key.SetValue("QuietUninstallString", "\"" + uninstallerExe + "\" --uninstall --silent", RegistryValueKind.String);
                    key.SetValue("HelpLink", "mailto:james.savoie+support@gmail.com", RegistryValueKind.String);
                    key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                    key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                    key.SetValue("EstimatedSize", 250, RegistryValueKind.DWord);
                }
            }

            // Configure background auto-watcher
            if (enableWatcher)
            {
                try
                {
                    var psi = new ProcessStartInfo
                    {
                        FileName = targetExe,
                        Arguments = "--install-background",
                        WorkingDirectory = installDir,
                        UseShellExecute = false,
                        CreateNoWindow = true
                    };
                    var proc = Process.Start(psi);
                    if (proc != null) proc.WaitForExit(4000);
                }
                catch { }
            }

            if (launchAfter)
            {
                try
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = targetExe,
                        WorkingDirectory = installDir,
                        UseShellExecute = true
                    });
                }
                catch { }
            }
        }

        public static void Uninstall(bool removeUserSettings)
        {
            StopRunningApp();

            // Remove Windows startup entry
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(RunStartupKey, true))
                {
                    if (key != null) key.DeleteValue(StartupValueName, false);
                }
            }
            catch { }

            string installDir = null;
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(UninstallRegPath, false))
                {
                    if (key != null) installDir = key.GetValue("InstallLocation") as string;
                }
            }
            catch { }

            if (string.IsNullOrEmpty(installDir))
                installDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');

            // Remove shortcuts
            try { if (File.Exists(StartMenuShortcutPath)) File.Delete(StartMenuShortcutPath); } catch { }
            try { if (File.Exists(DesktopShortcutPath)) File.Delete(DesktopShortcutPath); } catch { }

            // Remove Uninstall registry entry
            try { Registry.CurrentUser.DeleteSubKeyTree(UninstallRegPath, false); } catch { }

            // Remove installed app binary
            try
            {
                string installedExe = Path.Combine(installDir, "JumpListCustomizer.exe");
                if (File.Exists(installedExe)) File.Delete(installedExe);
            }
            catch { }

            // Optionally delete %APPDATA%\JumpListCustomizer
            if (removeUserSettings)
            {
                try
                {
                    if (Directory.Exists(AppDataSettingsDir))
                        Directory.Delete(AppDataSettingsDir, true);
                }
                catch { }
            }

            // Schedule cleanup of Uninstall.exe & installDir after this process exits
            if (!string.IsNullOrEmpty(installDir) && Directory.Exists(installDir))
            {
                try
                {
                    string cmd = "/c ping 127.0.0.1 -n 2 >nul & rmdir /s /q \"" + installDir + "\"";
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = "cmd.exe",
                        Arguments = cmd,
                        WindowStyle = ProcessWindowStyle.Hidden,
                        CreateNoWindow = true,
                        UseShellExecute = false
                    });
                }
                catch { }
            }
        }
    }

    internal class InstallerForm : Form
    {
        private readonly AppTheme theme;
        private TextBox txtInstallDir;
        private FluentToggleSwitch tglStartMenu;
        private FluentToggleSwitch tglDesktop;
        private FluentToggleSwitch tglWatcher;
        private FluentToggleSwitch tglLaunch;
        private FluentButton btnInstall;
        private FluentButton btnCancel;
        private Label lblStatus;

        public InstallerForm()
        {
            theme = AppTheme.Create(AppTheme.SystemPrefersDark());

            this.Text = "Setup - Windows 11 Jump List Customizer v1.0";
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = theme.WindowBg;
            this.ForeColor = theme.TextPrimary;
            this.Font = DwmHelper.CreateUiFont(9.5f);
            this.ClientSize = new Size(540, 460);

            try
            {
                string exePath = Assembly.GetExecutingAssembly().Location;
                this.Icon = Icon.ExtractAssociatedIcon(exePath);
            }
            catch { }
            this.HandleCreated += (s, e) => DwmHelper.ApplyWindowChrome(this, theme.IsDark);

            int pad = 22;
            int w = this.ClientSize.Width - (pad * 2);

            // Header
            var pic = new PictureBox
            {
                Location = new Point(pad, 18),
                Size = new Size(44, 44),
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.Transparent
            };
            try
            {
                string exePath = Assembly.GetExecutingAssembly().Location;
                using (var ico = Icon.ExtractAssociatedIcon(exePath))
                    if (ico != null) pic.Image = ico.ToBitmap();
            }
            catch { }
            this.Controls.Add(pic);

            var lblTitle = new Label
            {
                Text = "Windows 11 Jump List Customizer",
                Font = DwmHelper.CreateUiFont(13.5f, FontStyle.Bold),
                ForeColor = theme.TextPrimary,
                BackColor = Color.Transparent,
                Location = new Point(pic.Right + 14, 16),
                AutoSize = true
            };
            this.Controls.Add(lblTitle);

            var lblSub = new Label
            {
                Text = "Version 1.0  \u2022  Per-User Setup (No Admin Required)  \u2022  Open Source",
                Font = DwmHelper.CreateUiFont(8.6f),
                ForeColor = theme.TextSecondary,
                BackColor = Color.Transparent,
                Location = new Point(pic.Right + 15, lblTitle.Bottom + 3),
                AutoSize = true
            };
            this.Controls.Add(lblSub);

            // Install path card
            var pathCard = new FluentCard
            {
                Location = new Point(pad, pic.Bottom + 18),
                Size = new Size(w, 82),
                CardBackColor = theme.CardBg,
                BorderColor = theme.CardBorder,
                CornerRadius = 10
            };
            this.Controls.Add(pathCard);

            var lblDir = new Label
            {
                Text = "Installation Folder",
                Font = DwmHelper.CreateUiFont(9.2f, FontStyle.Bold),
                ForeColor = theme.TextPrimary,
                BackColor = theme.CardBg,
                Location = new Point(14, 12),
                AutoSize = true
            };
            pathCard.Controls.Add(lblDir);

            txtInstallDir = new TextBox
            {
                Text = InstallEngine.DefaultInstallDir,
                Location = new Point(14, lblDir.Bottom + 8),
                Width = w - 122,
                BackColor = theme.InputBg,
                ForeColor = theme.TextPrimary,
                BorderStyle = BorderStyle.FixedSingle,
                Font = DwmHelper.CreateUiFont(9.2f)
            };
            pathCard.Controls.Add(txtInstallDir);

            var btnBrowse = new FluentButton
            {
                Text = "Browse...",
                Location = new Point(txtInstallDir.Right + 8, txtInstallDir.Top - 3),
                Size = new Size(86, 28),
                ButtonStyle = FluentButtonStyle.Secondary,
                Theme = theme,
                Font = DwmHelper.CreateUiFont(8.5f, FontStyle.Bold)
            };
            btnBrowse.Click += (s, e) =>
            {
                using (var fbd = new FolderBrowserDialog())
                {
                    fbd.SelectedPath = txtInstallDir.Text;
                    fbd.Description = "Choose installation folder for Jump List Customizer";
                    if (fbd.ShowDialog(this) == DialogResult.OK)
                    {
                        txtInstallDir.Text = fbd.SelectedPath;
                    }
                }
            };
            pathCard.Controls.Add(btnBrowse);

            // Options card
            var optCard = new FluentCard
            {
                Location = new Point(pad, pathCard.Bottom + 14),
                Size = new Size(w, 168),
                CardBackColor = theme.CardBg,
                BorderColor = theme.CardBorder,
                CornerRadius = 10
            };
            this.Controls.Add(optCard);

            var lblOpt = new Label
            {
                Text = "Installation Options",
                Font = DwmHelper.CreateUiFont(9.2f, FontStyle.Bold),
                ForeColor = theme.TextPrimary,
                BackColor = theme.CardBg,
                Location = new Point(14, 12),
                AutoSize = true
            };
            optCard.Controls.Add(lblOpt);

            tglStartMenu = new FluentToggleSwitch
            {
                Text = "Create Start Menu shortcut",
                Checked = true,
                Theme = theme,
                Location = new Point(14, lblOpt.Bottom + 10),
                Size = new Size(w - 28, 26)
            };
            optCard.Controls.Add(tglStartMenu);

            tglDesktop = new FluentToggleSwitch
            {
                Text = "Create Desktop shortcut",
                Checked = false,
                Theme = theme,
                Location = new Point(14, tglStartMenu.Bottom + 6),
                Size = new Size(w - 28, 26)
            };
            optCard.Controls.Add(tglDesktop);

            tglWatcher = new FluentToggleSwitch
            {
                Text = "Enable background Jump List auto-watcher & start with Windows",
                Checked = true,
                Theme = theme,
                Location = new Point(14, tglDesktop.Bottom + 6),
                Size = new Size(w - 28, 26)
            };
            optCard.Controls.Add(tglWatcher);

            tglLaunch = new FluentToggleSwitch
            {
                Text = "Launch Jump List Customizer after installation",
                Checked = true,
                Theme = theme,
                Location = new Point(14, tglWatcher.Bottom + 6),
                Size = new Size(w - 28, 26)
            };
            optCard.Controls.Add(tglLaunch);

            // Footer note & buttons
            lblStatus = new Label
            {
                Text = "Settings are stored cleanly in %APPDATA%\\JumpListCustomizer.",
                Font = DwmHelper.CreateUiFont(8.4f),
                ForeColor = theme.TextMuted,
                BackColor = Color.Transparent,
                Location = new Point(pad, optCard.Bottom + 12),
                Size = new Size(w, 20)
            };
            this.Controls.Add(lblStatus);

            int btnY = lblStatus.Bottom + 14;
            btnCancel = new FluentButton
            {
                Text = "Cancel",
                Location = new Point(pad, btnY),
                Size = new Size(106, 38),
                ButtonStyle = FluentButtonStyle.Secondary,
                Theme = theme
            };
            btnCancel.Click += (s, e) => this.Close();
            this.Controls.Add(btnCancel);

            btnInstall = new FluentButton
            {
                Text = "Install v1.0",
                Location = new Point(this.ClientSize.Width - pad - 148, btnY),
                Size = new Size(148, 38),
                ButtonStyle = FluentButtonStyle.Primary,
                Theme = theme
            };
            btnInstall.Click += BtnInstall_Click;
            this.Controls.Add(btnInstall);

            this.ClientSize = new Size(540, btnInstall.Bottom + 22);
        }

        private void BtnInstall_Click(object sender, EventArgs e)
        {
            string dir = (txtInstallDir.Text ?? "").Trim();
            if (string.IsNullOrEmpty(dir))
            {
                MessageBox.Show("Please specify a valid installation folder.", "Setup", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            btnInstall.Enabled = false;
            btnCancel.Enabled = false;
            lblStatus.Text = "Installing Jump List Customizer...";
            Application.DoEvents();

            try
            {
                InstallEngine.Install(dir, tglStartMenu.Checked, tglDesktop.Checked, tglWatcher.Checked, tglLaunch.Checked);
                if (!tglLaunch.Checked)
                {
                    MessageBox.Show(
                        "Windows 11 Jump List Customizer v1.0 has been installed to:\n" + dir,
                        "Installation Complete",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information
                    );
                }
                this.Close();
            }
            catch (Exception ex)
            {
                btnInstall.Enabled = true;
                btnCancel.Enabled = true;
                lblStatus.Text = "Installation failed.";
                MessageBox.Show("Installation failed:\n" + ex.Message, "Setup Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    internal class UninstallerForm : Form
    {
        private readonly AppTheme theme;
        private FluentToggleSwitch tglRemoveSettings;

        public UninstallerForm()
        {
            theme = AppTheme.Create(AppTheme.SystemPrefersDark());

            this.Text = "Uninstall Windows 11 Jump List Customizer";
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = theme.WindowBg;
            this.ForeColor = theme.TextPrimary;
            this.Font = DwmHelper.CreateUiFont(9.5f);
            this.ClientSize = new Size(480, 240);

            try
            {
                string exePath = Assembly.GetExecutingAssembly().Location;
                this.Icon = Icon.ExtractAssociatedIcon(exePath);
            }
            catch { }
            this.HandleCreated += (s, e) => DwmHelper.ApplyWindowChrome(this, theme.IsDark);

            int pad = 22;
            int w = this.ClientSize.Width - (pad * 2);

            var lblTitle = new Label
            {
                Text = "Uninstall Jump List Customizer?",
                Font = DwmHelper.CreateUiFont(13f, FontStyle.Bold),
                ForeColor = theme.TextPrimary,
                BackColor = Color.Transparent,
                Location = new Point(pad, 20),
                AutoSize = true
            };
            this.Controls.Add(lblTitle);

            var lblDesc = new Label
            {
                Text = "This will stop the background watcher, remove the Windows startup entry, and delete the application and its shortcuts.",
                Font = DwmHelper.CreateUiFont(9f),
                ForeColor = theme.TextSecondary,
                BackColor = Color.Transparent,
                Location = new Point(pad, lblTitle.Bottom + 8),
                Size = new Size(w, 40)
            };
            this.Controls.Add(lblDesc);

            var optCard = new FluentCard
            {
                Location = new Point(pad, lblDesc.Bottom + 10),
                Size = new Size(w, 50),
                CardBackColor = theme.CardBg,
                BorderColor = theme.CardBorder,
                CornerRadius = 9
            };
            this.Controls.Add(optCard);

            tglRemoveSettings = new FluentToggleSwitch
            {
                Text = "Also delete saved settings in %APPDATA%\\JumpListCustomizer",
                Checked = false,
                Theme = theme,
                Location = new Point(12, 12),
                Size = new Size(w - 24, 26)
            };
            optCard.Controls.Add(tglRemoveSettings);

            int btnY = optCard.Bottom + 20;
            var btnCancel = new FluentButton
            {
                Text = "Cancel",
                Location = new Point(pad, btnY),
                Size = new Size(104, 36),
                ButtonStyle = FluentButtonStyle.Secondary,
                Theme = theme
            };
            btnCancel.Click += (s, e) => this.Close();
            this.Controls.Add(btnCancel);

            var btnUninstall = new FluentButton
            {
                Text = "Uninstall",
                Location = new Point(this.ClientSize.Width - pad - 128, btnY),
                Size = new Size(128, 36),
                ButtonStyle = FluentButtonStyle.Danger,
                Theme = theme
            };
            btnUninstall.Click += (s, e) =>
            {
                try
                {
                    InstallEngine.Uninstall(tglRemoveSettings.Checked);
                    MessageBox.Show("Windows 11 Jump List Customizer has been uninstalled.", "Uninstall Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    this.Close();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Uninstall error:\n" + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };
            this.Controls.Add(btnUninstall);

            this.ClientSize = new Size(480, btnUninstall.Bottom + 22);
        }
    }

    internal static class InstallerProgram
    {
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [STAThread]
        private static void Main(string[] args)
        {
            bool isUninstall = args != null && args.Any(a => string.Equals(a, "--uninstall", StringComparison.OrdinalIgnoreCase) || string.Equals(a, "/uninstall", StringComparison.OrdinalIgnoreCase));
            bool isSilent = args != null && args.Any(a => string.Equals(a, "--silent", StringComparison.OrdinalIgnoreCase) || string.Equals(a, "/S", StringComparison.OrdinalIgnoreCase));

            if (isSilent)
            {
                try
                {
                    if (isUninstall)
                        InstallEngine.Uninstall(false);
                    else
                        InstallEngine.Install(InstallEngine.DefaultInstallDir, true, false, true, false);
                }
                catch { }
                return;
            }

            try { SetProcessDPIAware(); } catch { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            if (isUninstall)
                Application.Run(new UninstallerForm());
            else
                Application.Run(new InstallerForm());
        }
    }
}
