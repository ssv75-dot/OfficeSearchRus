using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

namespace OfficeSearchRu
{
    internal static class SetupLauncher
    {
        private const string AppName = "Поиск в Office";
        private const string AppExeName = "OfficeSearchRu.exe";
        private const string SetupExeName = "OfficeSearchRuSetup.exe";
        private const string Publisher = "OfficeSearchRu";
        private const string Version = "1.0.0";
        private const string UninstallKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\OfficeSearchRu";

        [STAThread]
        private static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            var uninstall = HasSwitch(args, "uninstall");
            if (uninstall)
                RunUninstall();
            else
                RunInstall();
        }

        private static bool HasSwitch(string[] args, string name)
        {
            foreach (var arg in args)
            {
                if (string.Equals(arg, "-" + name, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(arg, "/" + name, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        private static string SourceDir
        {
            get { return Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location); }
        }

        private static string InstallDir
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "OfficeSearchRu"); }
        }

        private static string InstalledExePath
        {
            get { return Path.Combine(InstallDir, AppExeName); }
        }

        private static void RunInstall()
        {
            var portableExe = Path.Combine(SourceDir, "OfficeSearchRuPortable.exe");
            if (!File.Exists(portableExe))
            {
                ShowError("Не найден файл OfficeSearchRuPortable.exe рядом с установщиком.");
                return;
            }

            var message = "Установить программу «" + AppName + "»?\n\n" +
                          "Папка установки:\n" + InstallDir + "\n\n" +
                          "Будут созданы ярлыки на рабочем столе и в меню «Пуск».";
            if (MessageBox.Show(message, AppName + " — установка", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            using (var progress = new SetupProgressForm("Установка «" + AppName + "»..."))
            {
                progress.Show();
                Application.DoEvents();

                try
                {
                    InstallApp(portableExe, progress);
                }
                catch (Exception ex)
                {
                    progress.Close();
                    ShowError("Не удалось выполнить установку:\n" + ex.Message);
                    return;
                }
            }

            var done = "Установка завершена.\n\n" +
                       "Ярлыки созданы на рабочем столе и в меню «Пуск».\n\n" +
                       "Запустить программу сейчас?";
            if (MessageBox.Show(done, AppName + " — установка", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                StartInstalledApp();
        }

        private static void RunUninstall()
        {
            if (!Directory.Exists(InstallDir) && Registry.CurrentUser.OpenSubKey(UninstallKeyPath) == null)
            {
                ShowInfo("Программа не установлена или уже удалена.");
                return;
            }

            if (MessageBox.Show(
                    "Удалить программу «" + AppName + "»?",
                    AppName + " — удаление",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            try
            {
                UninstallApp();
            }
            catch (Exception ex)
            {
                ShowError("Не удалось удалить программу:\n" + ex.Message);
                return;
            }

            ShowInfo("Программа удалена.");
        }

        private static void InstallApp(string portableExe, SetupProgressForm progress)
        {
            progress.SetStatus("Копирование файлов...");
            Directory.CreateDirectory(InstallDir);

            File.Copy(portableExe, InstalledExePath, true);
            CopyIfExists("OfficeSearchRu.ini", InstallDir);
            CopyIfExists("OfficeSearchRu.ico", InstallDir);
            CopyIfExists("README.md", InstallDir);

            progress.SetStatus("Создание ярлыков...");
            var iconPath = InstalledExePath;

            var startMenuDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), AppName);
            Directory.CreateDirectory(startMenuDir);
            var startMenuLink = Path.Combine(startMenuDir, AppName + ".lnk");
            var desktopLink = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), AppName + ".lnk");

            if (File.Exists(desktopLink))
                File.Delete(desktopLink);
            if (File.Exists(startMenuLink))
                File.Delete(startMenuLink);

            CreateShortcut(startMenuLink, InstalledExePath, InstallDir, iconPath, AppName);
            CreateShortcut(desktopLink, InstalledExePath, InstallDir, iconPath, AppName);
            RefreshShortcutIcons();

            progress.SetStatus("Регистрация в системе...");
            RegisterUninstallEntry();

            var setupExe = Assembly.GetExecutingAssembly().Location;
            if (!string.IsNullOrEmpty(setupExe) && File.Exists(setupExe))
                File.Copy(setupExe, Path.Combine(InstallDir, SetupExeName), true);

            progress.SetStatus("Готово.");
        }

        private static void UninstallApp()
        {
            var desktopLink = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), AppName + ".lnk");
            var startMenuDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), AppName);
            var startMenuLink = Path.Combine(startMenuDir, AppName + ".lnk");
            var runningExe = Assembly.GetExecutingAssembly().Location;

            if (File.Exists(desktopLink))
                File.Delete(desktopLink);
            if (File.Exists(startMenuLink))
                File.Delete(startMenuLink);
            if (Directory.Exists(startMenuDir))
                Directory.Delete(startMenuDir, true);

            try
            {
                Registry.CurrentUser.DeleteSubKey(UninstallKeyPath, false);
            }
            catch (ArgumentException)
            {
            }

            if (!Directory.Exists(InstallDir))
                return;

            foreach (var file in Directory.GetFiles(InstallDir))
            {
                if (string.Equals(file, runningExe, StringComparison.OrdinalIgnoreCase))
                    continue;

                File.Delete(file);
            }

            ScheduleFolderDeletion(InstallDir, runningExe);
        }

        private static void ScheduleFolderDeletion(string folder, string lockedFile)
        {
            var batchPath = Path.Combine(Path.GetTempPath(), "OfficeSearchRu_uninstall_" + Guid.NewGuid().ToString("N") + ".cmd");
            var script = new StringBuilder();
            script.AppendLine("@echo off");
            script.AppendLine(":retry");
            script.AppendLine("timeout /t 1 /nobreak >nul");
            script.AppendLine("del /f /q \"" + lockedFile + "\" 2>nul");
            script.AppendLine("rd /s /q \"" + folder + "\" 2>nul");
            script.AppendLine("if exist \"" + folder + "\" goto retry");
            script.AppendLine("del /f /q \"%~f0\"");
            File.WriteAllText(batchPath, script.ToString(), Encoding.ASCII);

            Process.Start(new ProcessStartInfo
            {
                FileName = batchPath,
                CreateNoWindow = true,
                UseShellExecute = false,
                WindowStyle = ProcessWindowStyle.Hidden
            });
        }

        private static void CopyIfExists(string fileName, string targetDir)
        {
            var source = Path.Combine(SourceDir, fileName);
            if (File.Exists(source))
                File.Copy(source, Path.Combine(targetDir, fileName), true);
        }

        private static void RefreshShortcutIcons()
        {
            SHChangeNotify(0x08000000, 0x0000, IntPtr.Zero, IntPtr.Zero);
        }

        [DllImport("shell32.dll")]
        private static extern void SHChangeNotify(uint wEventId, uint uFlags, IntPtr dwItem1, IntPtr dwItem2);

        private static void CreateShortcut(string linkPath, string targetPath, string workingDir, string iconPath, string description)
        {
            var shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType == null)
                throw new InvalidOperationException("Не удалось создать ярлык.");

            dynamic shell = Activator.CreateInstance(shellType);
            dynamic shortcut = shell.CreateShortcut(linkPath);
            shortcut.TargetPath = targetPath;
            shortcut.WorkingDirectory = workingDir;
            shortcut.IconLocation = iconPath + ",0";
            shortcut.Description = description;
            shortcut.Save();
        }

        private static void RegisterUninstallEntry()
        {
            var uninstallExe = Path.Combine(InstallDir, SetupExeName);
            var uninstallString = "\"" + uninstallExe + "\" -Uninstall";

            using (var key = Registry.CurrentUser.CreateSubKey(UninstallKeyPath))
            {
                if (key == null)
                    throw new InvalidOperationException("Не удалось записать сведения об установке.");

                key.SetValue("DisplayName", AppName, RegistryValueKind.String);
                key.SetValue("DisplayVersion", Version, RegistryValueKind.String);
                key.SetValue("Publisher", Publisher, RegistryValueKind.String);
                key.SetValue("InstallLocation", InstallDir, RegistryValueKind.String);
                key.SetValue("DisplayIcon", InstalledExePath, RegistryValueKind.String);
                key.SetValue("UninstallString", uninstallString, RegistryValueKind.String);
                key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
            }
        }

        private static void StartInstalledApp()
        {
            if (!File.Exists(InstalledExePath))
            {
                ShowError("Не найден установленный файл программы.");
                return;
            }

            Process.Start(InstalledExePath);
        }

        private static void ShowError(string message)
        {
            MessageBox.Show(message, AppName + " — установка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        private static void ShowInfo(string message)
        {
            MessageBox.Show(message, AppName + " — установка", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    internal sealed class SetupProgressForm : Form
    {
        private readonly Label _statusLabel;
        private readonly ProgressBar _progressBar;

        public SetupProgressForm(string title)
        {
            Text = title;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ControlBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(420, 110);
            TopMost = true;

            _statusLabel = new Label
            {
                AutoSize = false,
                Location = new Point(20, 20),
                Size = new Size(380, 36),
                Text = "Подготовка..."
            };

            _progressBar = new ProgressBar
            {
                Location = new Point(20, 65),
                Size = new Size(380, 24),
                Style = ProgressBarStyle.Marquee,
                MarqueeAnimationSpeed = 30
            };

            Controls.Add(_statusLabel);
            Controls.Add(_progressBar);
        }

        public void SetStatus(string text)
        {
            _statusLabel.Text = text;
            Application.DoEvents();
        }
    }
}
