using System;
using System.IO;
using System.Net;
using System.Text;

namespace TranscriptKeywordSearch
{
    internal static class HtmlReportBuilder
    {
        public static string SaveReport(SearchResponse response, string outputDirectory)
        {
            if (response == null)
            {
                throw new ArgumentNullException("response");
            }

            if (string.IsNullOrWhiteSpace(outputDirectory))
            {
                throw new ArgumentException("outputDirectory");
            }

            Directory.CreateDirectory(outputDirectory);

            string fileName = "search_results_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") + ".html";
            string reportPath = Path.Combine(outputDirectory, fileName);
            string html = BuildHtml(response);

            File.WriteAllText(reportPath, html, new UTF8Encoding(true));
            return reportPath;
        }

        private static string BuildHtml(SearchResponse response)
        {
            StringBuilder html = new StringBuilder();
            html.AppendLine("<!DOCTYPE html>");
            html.AppendLine("<html lang=\"zh-Hant\">");
            html.AppendLine("<head>");
            html.AppendLine("  <meta charset=\"utf-8\" />");
            html.AppendLine("  <meta name=\"viewport\" content=\"width=device-width, initial-scale=1\" />");
            html.AppendLine("  <title>搜尋結果報表</title>");
            html.AppendLine("  <style>");
            html.AppendLine("    body { font-family: 'Microsoft JhengHei UI', sans-serif; margin: 24px; background: #f7f8fa; color: #1e293b; }");
            html.AppendLine("    h1 { margin: 0 0 8px; font-size: 28px; }");
            html.AppendLine("    .summary, .file-group { background: #ffffff; border: 1px solid #d7deea; border-radius: 12px; padding: 16px 18px; box-shadow: 0 8px 24px rgba(15, 23, 42, 0.06); }");
            html.AppendLine("    .summary { margin-bottom: 18px; }");
            html.AppendLine("    .summary-row { margin: 6px 0; line-height: 1.6; }");
            html.AppendLine("    .hits { display: block; }");
            html.AppendLine("    .file-group { margin-bottom: 14px; }");
            html.AppendLine("    .file-title { font-size: 18px; font-weight: 700; margin-bottom: 10px; }");
            html.AppendLine("    .meta { margin: 4px 0; line-height: 1.6; word-break: break-all; }");
            html.AppendLine("    .occurrence { margin-top: 14px; padding-top: 14px; border-top: 1px dashed #d7deea; }");
            html.AppendLine("    .occurrence:first-of-type { margin-top: 0; padding-top: 0; border-top: 0; }");
            html.AppendLine("    .snippet { margin-top: 12px; padding: 12px 14px; background: #f8fafc; border-left: 4px solid #2563eb; border-radius: 8px; line-height: 1.8; word-break: break-word; }");
            html.AppendLine("    .matched-text { color: #dc2626; font-weight: 700; }");
            html.AppendLine("    a { color: #1d4ed8; text-decoration: none; }");
            html.AppendLine("    a:hover { text-decoration: underline; }");
            html.AppendLine("    .empty { padding: 24px; background: #ffffff; border: 1px dashed #cbd5e1; border-radius: 12px; }");
            html.AppendLine("  </style>");
            html.AppendLine("</head>");
            html.AppendLine("<body>");
            html.AppendLine("  <h1>搜尋結果報表</h1>");
            html.AppendLine("  <div class=\"summary\">");
            html.AppendLine("    <div class=\"summary-row\"><strong>查詢關鍵字：</strong>" + Encode(string.Join(", ", response.Summary.Keywords)) + "</div>");
            html.AppendLine("    <div class=\"summary-row\"><strong>實際搜尋詞：</strong>" + Encode(string.Join(", ", response.Summary.ExpandedKeywords)) + "</div>");
            html.AppendLine("    <div class=\"summary-row\"><strong>掃描檔案數：</strong>" + response.Summary.TotalFilesScanned + "</div>");
            html.AppendLine("    <div class=\"summary-row\"><strong>命中檔案數：</strong>" + response.Summary.MatchedFiles + "</div>");
            html.AppendLine("    <div class=\"summary-row\"><strong>命中次數：</strong>" + response.Summary.TotalMatchOccurrences + "</div>");
            html.AppendLine("    <div class=\"summary-row\"><strong>失敗檔案數：</strong>" + response.Summary.FailedFiles + "</div>");
            html.AppendLine("  </div>");

            var groups = SearchResultFormatter.GroupByFile(response.Results);

            if (groups.Count == 0)
            {
                html.AppendLine("  <div class=\"empty\">沒有命中結果。</div>");
            }
            else
            {
                html.AppendLine("  <div class=\"hits\">");

                foreach (SearchResultGroup group in groups)
                {
                    string fileUrl = BuildFileUrl(group.FilePath);

                    html.AppendLine("    <div class=\"file-group\">");
                    html.AppendLine("      <div class=\"file-title\">#" + group.FileGroupNumber + " <a href=\"" + fileUrl + "\">" + Encode(group.FileName) + "</a></div>");
                    html.AppendLine("      <div class=\"meta\"><strong>完整路徑：</strong><a href=\"" + fileUrl + "\">" + Encode(group.FilePath) + "</a></div>");

                    foreach (SearchResultItem item in group.Results)
                    {
                        html.AppendLine("      <div class=\"occurrence\">");
                        html.AppendLine("        <div class=\"meta\"><strong>命中關鍵字：</strong>" + Encode(item.MatchedKeyword) + "</div>");
                        html.AppendLine("        <div class=\"meta\"><strong>原始關鍵字：</strong>" + Encode(string.Join(", ", item.SourceKeywords)) + "</div>");
                        html.AppendLine("        <div class=\"snippet\">" + BuildSnippetHtml(item) + "</div>");
                        html.AppendLine("      </div>");
                    }

                    html.AppendLine("    </div>");
                }

                html.AppendLine("  </div>");
            }

            html.AppendLine("</body>");
            html.AppendLine("</html>");
            return html.ToString();
        }

        private static string BuildSnippetHtml(SearchResultItem item)
        {
            StringBuilder html = new StringBuilder();

            if (item.HasLeadingEllipsis)
            {
                html.Append("...");
            }

            html.Append(Encode(item.ContextBefore));
            html.Append("<span class=\"matched-text\">");
            html.Append(Encode(item.MatchedText));
            html.Append("</span>");
            html.Append(Encode(item.ContextAfter));

            if (item.HasTrailingEllipsis)
            {
                html.Append("...");
            }

            return html.ToString();
        }

        private static string BuildFileUrl(string filePath)
        {
            return new Uri(filePath).AbsoluteUri;
        }

        private static string Encode(string value)
        {
            return WebUtility.HtmlEncode(value ?? string.Empty);
        }
    }
}
