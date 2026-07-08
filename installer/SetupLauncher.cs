using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace OfficeSearchRu
{
    internal static class SetupLauncher
    {
        [STAThread]
        private static void Main()
        {
            var dir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            var setupScript = Path.Combine(dir, "Setup.ps1");

            if (!File.Exists(setupScript))
            {
                MessageBox.Show(
                    "Не найден файл Setup.ps1 рядом с установщиком.",
                    "Поиск в Office — установка",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                return;
            }

            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "powershell.exe",
                    Arguments = "-NoProfile -ExecutionPolicy Bypass -File \"" + setupScript + "\"",
                    WorkingDirectory = dir,
                    UseShellExecute = false
                };
                var process = Process.Start(psi);
                if (process != null)
                    process.WaitForExit();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось запустить установку:\n" + ex.Message,
                    "Поиск в Office — установка",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }
    }
}
