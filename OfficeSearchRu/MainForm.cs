using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace OfficeSearchRu
{
    internal sealed class MainForm : Form
    {
        private readonly AppConfig _config = new AppConfig();
        private readonly FolderHistory _folderHistory;
        private readonly FileSearcher _searcher = new FileSearcher();
        private Thread _searchThread;
        private bool _isSearching;

        private TextBox _txtFolder;
        private TextBox _txtSearch;
        private TextBox _txtFilePattern;
        private Button _btnBrowse;
        private Button _btnFolderHistory;
        private ContextMenuStrip _folderHistoryMenu;
        private Button _btnSearch;
        private Button _btnCancel;
        private CheckBox _chkSubFolders;
        private CheckBox _chkMatchCase;
        private CheckBox _chkWordForms;
        private CheckBox _chkFilenameOnly;
        private RadioButton _rbAny;
        private RadioButton _rbAll;
        private ListView _lvFiles;
        private ProgressBar _progress;
        private Label _lblStatus;
        private Label _lblInfo;
        private ToolStripMenuItem _mnuMatchedOnly;
        private int _resultCount;

        public MainForm()
        {
            _folderHistory = new FolderHistory(_config.ConfigPath);
            InitializeComponent();
            LoadApplicationIcon();
            WireEvents();
            UpdateInfoLabel();
            LoadLastFolder();
        }

        private void LoadLastFolder()
        {
            if (_folderHistory.Folders.Count > 0)
                _txtFolder.Text = _folderHistory.Folders[0];
        }

        private void LoadApplicationIcon()
        {
            try
            {
                var iconPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "OfficeSearchRu.ico");
                if (File.Exists(iconPath))
                    Icon = new Icon(iconPath);
            }
            catch
            {
                // иконка необязательна
            }
        }

        private void InitializeComponent()
        {
            Text = "Поиск в Office";
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(900, 600);
            ClientSize = new Size(980, 640);
            KeyPreview = true;

            var menu = new MenuStrip();
            var mnuFile = new ToolStripMenuItem("Файл");
            var mnuEdit = new ToolStripMenuItem("Правка");
            var mnuHelp = new ToolStripMenuItem("Справка");

            var mnuQuit = new ToolStripMenuItem("Выход", null, (s, e) => Close());
            mnuQuit.ShortcutKeys = Keys.Alt | Keys.F4;
            mnuFile.DropDownItems.Add(mnuQuit);

            var mnuCopyResult = new ToolStripMenuItem("Копировать результат в буфер", null, CopyResultToClipboard);
            var mnuCopyName = new ToolStripMenuItem("Копировать имя файла", null, CopySelectedFilename);
            var mnuOpenDefault = new ToolStripMenuItem("Открыть файл (по умолчанию)", null, OpenSelectedDefault);
            var mnuOpenChosen = new ToolStripMenuItem("Открыть через выбранную программу...", null, OpenSelectedWithApp);
            var mnuDelete = new ToolStripMenuItem("Удалить выбранный файл", null, DeleteSelectedFile);
            var mnuEditConfig = new ToolStripMenuItem("Редактировать файл настроек", null, EditConfigFile);
            _mnuMatchedOnly = new ToolStripMenuItem("Показывать только совпадения")
            {
                Checked = false,
                CheckOnClick = true
            };

            mnuEdit.DropDownItems.AddRange(new ToolStripItem[]
            {
                mnuCopyResult, mnuCopyName, new ToolStripSeparator(),
                mnuOpenDefault, mnuOpenChosen, new ToolStripSeparator(),
                mnuDelete, new ToolStripSeparator(),
                mnuEditConfig, _mnuMatchedOnly
            });

            var mnuHow = new ToolStripMenuItem("Как пользоваться", null, (s, e) => ShowHelp());
            mnuHow.ShortcutKeys = Keys.F1;
            var mnuAbout = new ToolStripMenuItem("О программе", null, (s, e) => new AboutForm().ShowDialog(this));
            mnuHelp.DropDownItems.AddRange(new ToolStripItem[] { mnuHow, mnuAbout });

            menu.Items.AddRange(new ToolStripItem[] { mnuFile, mnuEdit, mnuHelp });
            MainMenuStrip = menu;
            Controls.Add(menu);

            var lblFolder = new Label { Text = "Папка для поиска:", AutoSize = true, Location = new Point(12, 36) };
            _txtFolder = new TextBox { Location = new Point(140, 33), Width = 670, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            _btnFolderHistory = new Button
            {
                Text = "▼",
                Location = new Point(815, 31),
                Size = new Size(28, 27),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                TabStop = false
            };
            _btnBrowse = new Button { Text = "Обзор...", Location = new Point(850, 31), Size = new Size(110, 27), Anchor = AnchorStyles.Top | AnchorStyles.Right };
            _folderHistoryMenu = new ContextMenuStrip();

            var lblSearch = new Label { Text = "Слова для поиска:", AutoSize = true, Location = new Point(12, 68) };
            _txtSearch = new TextBox
            {
                Location = new Point(140, 65),
                Width = 700,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                Text = ""
            };

            var lblPattern = new Label { Text = "Маска файлов:", AutoSize = true, Location = new Point(12, 100) };
            _txtFilePattern = new TextBox
            {
                Location = new Point(140, 97),
                Width = 200,
                Text = "*.*"
            };

            var gbOptions = new GroupBox
            {
                Text = "Параметры поиска",
                Location = new Point(12, 130),
                Size = new Size(948, 95),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            _chkSubFolders = new CheckBox { Text = "Включая подпапки", Location = new Point(15, 25), AutoSize = true, Checked = true };
            _chkMatchCase = new CheckBox { Text = "Учитывать регистр", Location = new Point(180, 25), AutoSize = true };
            _chkWordForms = new CheckBox { Text = "Все формы слов", Location = new Point(350, 25), AutoSize = true, Checked = true };
            _chkFilenameOnly = new CheckBox { Text = "Только в имени файла", Location = new Point(520, 25), AutoSize = true };

            _rbAny = new RadioButton { Text = "Любое слово (ИЛИ)", Location = new Point(15, 58), AutoSize = true, Checked = true };
            _rbAll = new RadioButton { Text = "Все слова (И)", Location = new Point(200, 58), AutoSize = true };

            gbOptions.Controls.AddRange(new Control[] { _chkSubFolders, _chkMatchCase, _chkWordForms, _chkFilenameOnly, _rbAny, _rbAll });

            _btnSearch = new Button { Text = "Искать", Location = new Point(12, 235), Size = new Size(120, 32) };
            _btnCancel = new Button { Text = "Отмена", Location = new Point(140, 235), Size = new Size(120, 32), Enabled = false };

            _progress = new ProgressBar { Location = new Point(280, 240), Size = new Size(500, 22), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            _lblStatus = new Label { Text = "Готово", Location = new Point(790, 243), AutoSize = true, Anchor = AnchorStyles.Top | AnchorStyles.Right };

            _lblInfo = new Label
            {
                Location = new Point(12, 275),
                Size = new Size(948, 40),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                Text = _config.GetSearchDescription()
            };

            _lvFiles = new ListView
            {
                Location = new Point(12, 320),
                Size = new Size(948, 280),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                View = View.Details,
                FullRowSelect = true,
                GridLines = true,
                MultiSelect = false,
                HideSelection = false
            };
            _lvFiles.Columns.Add("Файл", 220);
            _lvFiles.Columns.Add("Папка", 360);
            _lvFiles.Columns.Add("Размер", 90, HorizontalAlignment.Right);
            _lvFiles.Columns.Add("Статус", 120);
            _lvFiles.Columns.Add("Слова", 140);

            var ctx = new ContextMenuStrip();
            ctx.Items.Add("Открыть файл", null, OpenSelectedDefault);
            ctx.Items.Add("Открыть через программу...", null, OpenSelectedWithApp);
            ctx.Items.Add("Копировать имя файла", null, CopySelectedFilename);
            ctx.Items.Add("Копировать результат", null, CopyResultToClipboard);
            ctx.Items.Add(new ToolStripSeparator());
            ctx.Items.Add("Удалить файл", null, DeleteSelectedFile);
            _lvFiles.ContextMenuStrip = ctx;

            Controls.AddRange(new Control[]
            {
                lblFolder, _txtFolder, _btnFolderHistory, _btnBrowse,
                lblSearch, _txtSearch,
                lblPattern, _txtFilePattern,
                gbOptions, _btnSearch, _btnCancel, _progress, _lblStatus, _lblInfo, _lvFiles
            });
            Controls.Add(menu);
            AdjustFolderLayout();
            Resize += (s, e) => AdjustFolderLayout();
        }

        private void AdjustFolderLayout()
        {
            const int margin = 4;
            var right = ClientSize.Width - 12;
            _btnBrowse.Left = right - _btnBrowse.Width;
            _btnFolderHistory.Left = _btnBrowse.Left - _btnFolderHistory.Width - margin;
            _txtFolder.Width = Math.Max(120, _btnFolderHistory.Left - _txtFolder.Left - margin);
        }

        private void WireEvents()
        {
            _btnBrowse.Click += (s, e) => BrowseFolder();
            _btnFolderHistory.Click += (s, e) => ShowFolderHistory();
            _btnSearch.Click += (s, e) => StartSearch();
            _btnCancel.Click += (s, e) => CancelSearch();
            _lvFiles.DoubleClick += (s, e) => OpenSelectedDefault(s, e);
            _lvFiles.ColumnClick += LvFiles_ColumnClick;
            KeyDown += MainForm_KeyDown;

            _searcher.ResultFound += item =>
            {
                if (IsDisposed)
                    return;
                if (InvokeRequired)
                    BeginInvoke(new Action<SearchResultItem>(AddResult), item);
                else
                    AddResult(item);
            };
            _searcher.ProgressChanged += value =>
            {
                if (IsDisposed)
                    return;
                if (InvokeRequired)
                    BeginInvoke(new Action<int>(UpdateProgress), value);
                else
                    UpdateProgress(value);
            };
            _searcher.StatusChanged += text =>
            {
                if (IsDisposed)
                    return;
                if (InvokeRequired)
                    BeginInvoke(new Action<string>(UpdateStatus), text);
                else
                    UpdateStatus(text);
            };
            _searcher.SearchCompleted += () =>
            {
                if (IsDisposed)
                    return;
                if (InvokeRequired)
                    BeginInvoke(new Action(FinishSearch));
                else
                    FinishSearch();
            };
        }

        private void UpdateProgress(int value)
        {
            _progress.Value = Math.Max(0, Math.Min(100, value));
        }

        private void UpdateStatus(string text)
        {
            _lblStatus.Text = text;
        }

        private void MainForm_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.F1)
            {
                ShowHelp();
                e.Handled = true;
            }
        }

        private void ShowHelp()
        {
            new HelpForm().ShowDialog(this);
        }

        private void UpdateInfoLabel()
        {
            _lblInfo.Text = _config.GetSearchDescription() + Environment.NewLine + "Нажмите F1 для справки. Типы файлов настраиваются в OfficeSearchRu.ini.";
        }

        private void BrowseFolder()
        {
            using (var dlg = new FolderBrowserDialog())
            {
                dlg.Description = "Выберите папку для поиска.";
                if (!string.IsNullOrWhiteSpace(_txtFolder.Text) && Directory.Exists(_txtFolder.Text))
                    dlg.SelectedPath = _txtFolder.Text;

                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    _txtFolder.Text = dlg.SelectedPath;
                    _folderHistory.Add(dlg.SelectedPath);
                }
            }
        }

        private void ShowFolderHistory()
        {
            _folderHistoryMenu.Items.Clear();

            if (_folderHistory.Folders.Count == 0)
            {
                _folderHistoryMenu.Items.Add(new ToolStripMenuItem("(нет записей)") { Enabled = false });
            }
            else
            {
                foreach (var folder in _folderHistory.Folders)
                {
                    var path = folder;
                    var item = new ToolStripMenuItem(path);
                    item.Click += (s, e) =>
                    {
                        _txtFolder.Text = path;
                        _folderHistory.Add(path);
                    };
                    _folderHistoryMenu.Items.Add(item);
                }
            }

            _folderHistoryMenu.Show(_btnFolderHistory, new Point(0, _btnFolderHistory.Height));
        }

        private void StartSearch()
        {
            if (_isSearching)
                return;

            var folder = _txtFolder.Text.Trim();
            if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
            {
                MessageBox.Show(this, "Укажите существующую папку для поиска.", "Папка не найдена",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var words = ParseSearchWords(_txtSearch.Text);
            if (words.Count == 0)
            {
                MessageBox.Show(this, "Введите хотя бы одно слово для поиска.", "Поиск",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (words.Count > 4)
            {
                MessageBox.Show(this, "Допускается не более 4 слов одновременно (из соображений производительности).",
                    "Длинный поиск", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (words.Any(w => w.Length < 3))
            {
                MessageBox.Show(this, "Каждое слово должно содержать не менее 3 символов.",
                    "Поиск", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _lvFiles.Items.Clear();
            _resultCount = 0;
            _progress.Value = 0;
            _lblStatus.Text = "Поиск...";
            _btnSearch.Enabled = false;
            _btnCancel.Enabled = true;
            _isSearching = true;
            _folderHistory.Add(folder);

            var options = new SearchOptions
            {
                Folder = folder,
                Words = words,
                MatchMode = _rbAll.Checked ? SearchMatchMode.All : SearchMatchMode.Any,
                Recursive = _chkSubFolders.Checked,
                MatchCase = _chkMatchCase.Checked,
                UseWordForms = _chkWordForms.Checked,
                FilenameOnly = _chkFilenameOnly.Checked,
                MatchedOnly = _mnuMatchedOnly.Checked,
                FilePattern = _txtFilePattern.Text.Trim(),
                Config = _config
            };

            _searchThread = new Thread(() => _searcher.Search(options)) { IsBackground = true };
            _searchThread.Start();
        }

        private static List<string> ParseSearchWords(string text)
        {
            return text
                .Split(new[] { ';', ',' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(w => w.Trim())
                .Where(w => w.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private void CancelSearch()
        {
            _searcher.Cancel();
            _lblStatus.Text = "Отмена...";
        }

        private void FinishSearch()
        {
            _isSearching = false;
            _btnSearch.Enabled = true;
            _btnCancel.Enabled = false;
            _lblStatus.Text = "Готово. Найдено: " + _resultCount;
        }

        private void AddResult(SearchResultItem item)
        {
            _lvFiles.BeginUpdate();
            try
            {
                var wordsText = string.Join(", ", item.WordMatches.Select(kv => kv.Key + (kv.Value ? " ✓" : " ✗")));
                var lvi = new ListViewItem(item.FileName) { Tag = item };
                lvi.SubItems.Add(item.Folder ?? string.Empty);
                lvi.SubItems.Add(FormatSize(item.FileSize));
                lvi.SubItems.Add(item.Status);
                lvi.SubItems.Add(wordsText);

                switch (item.StatusKind)
                {
                    case ResultStatusKind.Found:
                    case ResultStatusKind.Partial:
                        lvi.ForeColor = Color.DarkGreen;
                        break;
                    case ResultStatusKind.NotFound:
                        lvi.ForeColor = Color.DarkOrange;
                        break;
                    case ResultStatusKind.Error:
                        lvi.ForeColor = Color.Red;
                        break;
                }

                _lvFiles.Items.Add(lvi);
                _resultCount++;
            }
            finally
            {
                _lvFiles.EndUpdate();
            }
        }

        private static string FormatSize(long bytes)
        {
            if (bytes < 1024) return bytes + " Б";
            if (bytes < 1024 * 1024) return (bytes / 1024.0).ToString("0.#") + " КБ";
            return (bytes / (1024.0 * 1024.0)).ToString("0.##") + " МБ";
        }

        private SearchResultItem GetSelectedItem()
        {
            if (_lvFiles.SelectedItems.Count == 0)
                return null;
            return _lvFiles.SelectedItems[0].Tag as SearchResultItem;
        }

        private void OpenSelectedDefault(object sender, EventArgs e)
        {
            var item = GetSelectedItem();
            if (item == null)
            {
                MessageBox.Show(this, "Файл не выбран.", "Ничего не выбрано", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                Process.Start(item.FullPath);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Не удалось открыть файл:\n" + ex.Message, "Ошибка открытия файла",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OpenSelectedWithApp(object sender, EventArgs e)
        {
            var item = GetSelectedItem();
            if (item == null)
            {
                MessageBox.Show(this, "Файл не выбран.", "Ничего не выбрано", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (var dlg = new OpenFileDialog())
            {
                dlg.Title = "Выберите программу для открытия";
                dlg.Filter = "Исполняемые файлы (*.exe)|*.exe";
                if (dlg.ShowDialog(this) != DialogResult.OK)
                    return;

                try
                {
                    Process.Start(dlg.FileName, "\"" + item.FullPath + "\"");
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "Не удалось запустить программу:\n" + ex.Message, "Ошибка",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void CopySelectedFilename(object sender, EventArgs e)
        {
            var item = GetSelectedItem();
            if (item == null)
            {
                MessageBox.Show(this, "Файл не выбран.", "Ничего не выбрано", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                Clipboard.SetText(item.FullPath);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Не удалось скопировать имя файла:\n" + ex.Message, "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void CopyResultToClipboard(object sender, EventArgs e)
        {
            if (_lvFiles.Items.Count == 0)
            {
                MessageBox.Show(this, "Нет результатов для копирования.", "Пусто", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var sb = new StringBuilder();
            foreach (ListViewItem lvi in _lvFiles.Items)
            {
                var item = lvi.Tag as SearchResultItem;
                if (item == null) continue;
                sb.AppendLine(item.FullPath + "\t" + item.Status);
            }

            try
            {
                Clipboard.SetText(sb.ToString());
                _lblStatus.Text = "Результат скопирован в буфер.";
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Не удалось скопировать результат:\n" + ex.Message, "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void DeleteSelectedFile(object sender, EventArgs e)
        {
            var item = GetSelectedItem();
            if (item == null)
            {
                MessageBox.Show(this, "Файл не выбран.", "Ничего не выбрано", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var answer = MessageBox.Show(this, "Удалить файл?\n" + item.FullPath, "Подтверждение удаления",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (answer != DialogResult.Yes)
                return;

            try
            {
                File.Delete(item.FullPath);
                foreach (ListViewItem lvi in _lvFiles.Items)
                {
                    if (lvi.Tag == item)
                    {
                        _lvFiles.Items.Remove(lvi);
                        break;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Не удалось удалить файл:\n" + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void EditConfigFile(object sender, EventArgs e)
        {
            if (!File.Exists(_config.ConfigPath))
                _config.SaveToFile(_config.ConfigPath);

            try
            {
                Process.Start("notepad.exe", "\"" + _config.ConfigPath + "\"");
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Не удалось открыть файл настроек:\n" + ex.Message, "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private int _sortColumn = -1;
        private bool _sortAscending = true;

        private void LvFiles_ColumnClick(object sender, ColumnClickEventArgs e)
        {
            if (e.Column == _sortColumn)
                _sortAscending = !_sortAscending;
            else
            {
                _sortColumn = e.Column;
                _sortAscending = true;
            }

            _lvFiles.ListViewItemSorter = new ListViewItemComparer(e.Column, _sortAscending);
            _lvFiles.Sort();
        }

        private sealed class ListViewItemComparer : System.Collections.IComparer
        {
            private readonly int _column;
            private readonly bool _ascending;

            public ListViewItemComparer(int column, bool ascending)
            {
                _column = column;
                _ascending = ascending;
            }

            public int Compare(object x, object y)
            {
                var a = (ListViewItem)x;
                var b = (ListViewItem)y;
                var textA = a.SubItems.Count > _column ? a.SubItems[_column].Text : string.Empty;
                var textB = b.SubItems.Count > _column ? b.SubItems[_column].Text : string.Empty;
                var result = string.Compare(textA, textB, StringComparison.OrdinalIgnoreCase);
                return _ascending ? result : -result;
            }
        }
    }
}
