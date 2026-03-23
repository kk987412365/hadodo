using System;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace TranscriptKeywordSearch
{
    public sealed class MainForm : Form
    {
        private readonly TextBox keywordsTextBox;
        private readonly TextBox folderTextBox;
        private readonly TextBox synonymsTextBox;
        private readonly Button browseFolderButton;
        private readonly Button browseSynonymsButton;
        private readonly Button searchButton;
        private readonly Button clearButton;
        private readonly TextBox resultsTextBox;
        private readonly TextBox summaryTextBox;
        private readonly ToolStripStatusLabel statusLabel;

        public MainForm()
        {
            Text = "錄音文字檔關鍵字搜尋工具";
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(980, 680);
            Size = new Size(1180, 760);
            Font = new Font("Microsoft JhengHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);

            TableLayoutPanel rootLayout = new TableLayoutPanel();
            rootLayout.ColumnCount = 1;
            rootLayout.RowCount = 4;
            rootLayout.Dock = DockStyle.Fill;
            rootLayout.Padding = new Padding(12);
            rootLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            rootLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            rootLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            rootLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            GroupBox inputGroup = new GroupBox();
            inputGroup.Text = "搜尋條件";
            inputGroup.Dock = DockStyle.Fill;
            inputGroup.Padding = new Padding(12);
            inputGroup.AutoSize = true;
            inputGroup.AutoSizeMode = AutoSizeMode.GrowAndShrink;

            TableLayoutPanel inputLayout = new TableLayoutPanel();
            inputLayout.ColumnCount = 3;
            inputLayout.RowCount = 3;
            inputLayout.Dock = DockStyle.Fill;
            inputLayout.AutoSize = true;
            inputLayout.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            inputLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120F));
            inputLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            inputLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110F));
            inputLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            inputLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            inputLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            Label keywordsLabel = new Label();
            keywordsLabel.Text = "關鍵字";
            keywordsLabel.AutoSize = true;
            keywordsLabel.Anchor = AnchorStyles.Left;

            keywordsTextBox = new TextBox();
            keywordsTextBox.Dock = DockStyle.Fill;
            keywordsTextBox.Margin = new Padding(3, 3, 6, 6);

            Label keywordsHintLabel = new Label();
            keywordsHintLabel.Text = "以 || 分隔";
            keywordsHintLabel.AutoSize = true;
            keywordsHintLabel.Anchor = AnchorStyles.Left;
            keywordsHintLabel.ForeColor = Color.DimGray;

            Label folderLabel = new Label();
            folderLabel.Text = "資料夾路徑";
            folderLabel.AutoSize = true;
            folderLabel.Anchor = AnchorStyles.Left;

            folderTextBox = new TextBox();
            folderTextBox.Dock = DockStyle.Fill;
            folderTextBox.Margin = new Padding(3, 3, 6, 6);
            folderTextBox.Text = string.Empty;

            browseFolderButton = new Button();
            browseFolderButton.Text = "瀏覽資料夾";
            browseFolderButton.AutoSize = true;
            browseFolderButton.Click += BrowseFolderButton_Click;

            Label synonymsLabel = new Label();
            synonymsLabel.Text = "同義詞 JSON";
            synonymsLabel.AutoSize = true;
            synonymsLabel.Anchor = AnchorStyles.Left;

            synonymsTextBox = new TextBox();
            synonymsTextBox.Dock = DockStyle.Fill;
            synonymsTextBox.Margin = new Padding(3, 3, 6, 0);
            synonymsTextBox.Text = string.Empty;

            browseSynonymsButton = new Button();
            browseSynonymsButton.Text = "瀏覽檔案";
            browseSynonymsButton.AutoSize = true;
            browseSynonymsButton.Click += BrowseSynonymsButton_Click;

            inputLayout.Controls.Add(keywordsLabel, 0, 0);
            inputLayout.Controls.Add(keywordsTextBox, 1, 0);
            inputLayout.Controls.Add(keywordsHintLabel, 2, 0);
            inputLayout.Controls.Add(folderLabel, 0, 1);
            inputLayout.Controls.Add(folderTextBox, 1, 1);
            inputLayout.Controls.Add(browseFolderButton, 2, 1);
            inputLayout.Controls.Add(synonymsLabel, 0, 2);
            inputLayout.Controls.Add(synonymsTextBox, 1, 2);
            inputLayout.Controls.Add(browseSynonymsButton, 2, 2);

            inputGroup.Controls.Add(inputLayout);

            FlowLayoutPanel actionPanel = new FlowLayoutPanel();
            actionPanel.Dock = DockStyle.Fill;
            actionPanel.FlowDirection = FlowDirection.LeftToRight;
            actionPanel.AutoSize = true;
            actionPanel.WrapContents = false;
            actionPanel.Margin = new Padding(0, 8, 0, 8);

            searchButton = new Button();
            searchButton.Text = "開始搜尋";
            searchButton.AutoSize = true;
            searchButton.Padding = new Padding(10, 4, 10, 4);
            searchButton.Click += SearchButton_Click;

            clearButton = new Button();
            clearButton.Text = "清除結果";
            clearButton.AutoSize = true;
            clearButton.Padding = new Padding(10, 4, 10, 4);
            clearButton.Click += ClearButton_Click;

            actionPanel.Controls.Add(searchButton);
            actionPanel.Controls.Add(clearButton);

            SplitContainer contentSplit = new SplitContainer();
            contentSplit.Dock = DockStyle.Fill;
            contentSplit.Orientation = Orientation.Horizontal;
            contentSplit.SplitterDistance = 430;
            contentSplit.Panel1.Padding = new Padding(0, 0, 0, 6);
            contentSplit.Panel2.Padding = new Padding(0, 6, 0, 0);

            GroupBox resultsGroup = new GroupBox();
            resultsGroup.Text = "命中結果";
            resultsGroup.Dock = DockStyle.Fill;
            resultsGroup.Padding = new Padding(10);

            resultsTextBox = new TextBox();
            resultsTextBox.Dock = DockStyle.Fill;
            resultsTextBox.Multiline = true;
            resultsTextBox.ReadOnly = true;
            resultsTextBox.ScrollBars = ScrollBars.Both;
            resultsTextBox.BackColor = SystemColors.Window;
            resultsTextBox.WordWrap = false;
            resultsTextBox.Font = new Font("Consolas", 10F, FontStyle.Regular, GraphicsUnit.Point);
            resultsTextBox.Text = CreatePlaceholderLog();

            resultsGroup.Controls.Add(resultsTextBox);

            GroupBox summaryGroup = new GroupBox();
            summaryGroup.Text = "搜尋摘要";
            summaryGroup.Dock = DockStyle.Fill;
            summaryGroup.Padding = new Padding(10);

            summaryTextBox = new TextBox();
            summaryTextBox.Dock = DockStyle.Fill;
            summaryTextBox.Multiline = true;
            summaryTextBox.ReadOnly = true;
            summaryTextBox.ScrollBars = ScrollBars.Vertical;
            summaryTextBox.BackColor = SystemColors.Window;
            summaryTextBox.Font = new Font("Consolas", 10F, FontStyle.Regular, GraphicsUnit.Point);

            summaryGroup.Controls.Add(summaryTextBox);

            contentSplit.Panel1.Controls.Add(resultsGroup);
            contentSplit.Panel2.Controls.Add(summaryGroup);

            StatusStrip statusStrip = new StatusStrip();
            statusStrip.Dock = DockStyle.Fill;
            statusLabel = new ToolStripStatusLabel();
            statusLabel.Text = "請輸入搜尋條件後開始。";
            statusStrip.Items.Add(statusLabel);

            ApplyDefaultSynonymsPath();

            rootLayout.Controls.Add(inputGroup, 0, 0);
            rootLayout.Controls.Add(actionPanel, 0, 1);
            rootLayout.Controls.Add(contentSplit, 0, 2);
            rootLayout.Controls.Add(statusStrip, 0, 3);

            Controls.Add(rootLayout);
        }

        private async void SearchButton_Click(object sender, EventArgs e)
        {
            ToggleBusyState(true);
            SetStatus("搜尋中，請稍候...");

            try
            {
                SearchRequest request = new SearchRequest();
                request.RawKeywords = keywordsTextBox.Text;
                request.FolderPath = folderTextBox.Text;
                request.SynonymsPath = synonymsTextBox.Text;

                SearchResponse response = await Task.Run(() => SearchEngine.Execute(request));
                string reportDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "reports");
                response.Summary.HtmlReportPath = HtmlReportBuilder.SaveReport(response, reportDirectory);

                RenderResponse(response);
                SetStatus(string.Format("搜尋完成，命中 {0} 次。", response.Summary.TotalMatchOccurrences));
            }
            catch (SearchValidationException ex)
            {
                MessageBox.Show(this, ex.Message, "輸入或規則錯誤", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                SetStatus("搜尋已中止，請修正條件後重試。");
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "執行錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error);
                SetStatus("搜尋時發生未預期錯誤。");
            }
            finally
            {
                ToggleBusyState(false);
            }
        }

        private void BrowseFolderButton_Click(object sender, EventArgs e)
        {
            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = "選擇要搜尋的資料夾";
                dialog.ShowNewFolderButton = false;

                if (!string.IsNullOrWhiteSpace(folderTextBox.Text))
                {
                    dialog.SelectedPath = folderTextBox.Text.Trim();
                }

                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    folderTextBox.Text = dialog.SelectedPath;
                }
            }
        }

        private void BrowseSynonymsButton_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = "選擇同義詞規則檔";
                dialog.Filter = "JSON files (*.json)|*.json|All files (*.*)|*.*";
                dialog.CheckFileExists = true;
                dialog.Multiselect = false;

                if (!string.IsNullOrWhiteSpace(synonymsTextBox.Text))
                {
                    dialog.FileName = synonymsTextBox.Text.Trim();
                }

                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    synonymsTextBox.Text = dialog.FileName;
                }
            }
        }

        private void ClearButton_Click(object sender, EventArgs e)
        {
            resultsTextBox.Text = CreatePlaceholderLog();
            summaryTextBox.Clear();
            SetStatus("結果已清除。");
        }

        private void RenderResponse(SearchResponse response)
        {
            resultsTextBox.Text = SearchResultFormatter.BuildTextLog(response);
            resultsTextBox.SelectionStart = 0;
            resultsTextBox.SelectionLength = 0;
            resultsTextBox.ScrollToCaret();

            summaryTextBox.Text = SearchResultFormatter.BuildSummaryLog(response);
        }

        private void ToggleBusyState(bool isBusy)
        {
            searchButton.Enabled = !isBusy;
            clearButton.Enabled = !isBusy;
            browseFolderButton.Enabled = !isBusy;
            browseSynonymsButton.Enabled = !isBusy;
            keywordsTextBox.Enabled = !isBusy;
            folderTextBox.Enabled = !isBusy;
            synonymsTextBox.Enabled = !isBusy;
            UseWaitCursor = isBusy;
        }

        private void SetStatus(string message)
        {
            statusLabel.Text = message;
        }

        private void ApplyDefaultSynonymsPath()
        {
            string defaultSynonymsPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "synonyms.json");

            if (File.Exists(defaultSynonymsPath))
            {
                synonymsTextBox.Text = defaultSynonymsPath;
            }
        }

        private static string CreatePlaceholderLog()
        {
            return "請先執行搜尋，命中結果會以文字 log 顯示在這裡。";
        }
    }
}
