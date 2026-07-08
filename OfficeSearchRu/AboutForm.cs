using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace OfficeSearchRu
{
    internal sealed class AboutForm : Form
    {
        public AboutForm()
        {
            Text = "О программе";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(420, 260);

            var product = new Label
            {
                Text = "Поиск в Office",
                Font = new Font(Font.FontFamily, 14f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(20, 20)
            };

            var version = new Label
            {
                Text = "Версия: 1.0.0",
                AutoSize = true,
                Location = new Point(20, 55)
            };

            var description = new Label
            {
                Text = "Программа для поиска текста в документах Microsoft Office,\nLibreOffice и обычных текстовых файлах на локальном диске.",
                AutoSize = true,
                Location = new Point(20, 85)
            };

            var copyright = new Label
            {
                Text = "© 2026",
                AutoSize = true,
                Location = new Point(20, 150)
            };

            var ok = new Button
            {
                Text = "ОК",
                DialogResult = DialogResult.OK,
                Location = new Point(320, 210),
                Size = new Size(80, 28)
            };
            AcceptButton = ok;

            Controls.AddRange(new Control[] { product, version, description, copyright, ok });
        }
    }
}
