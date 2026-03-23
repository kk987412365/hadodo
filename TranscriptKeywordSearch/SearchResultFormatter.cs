using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace TranscriptKeywordSearch
{
    internal sealed class SearchResultGroup
    {
        public SearchResultGroup()
        {
            FileName = string.Empty;
            FilePath = string.Empty;
            Results = new List<SearchResultItem>();
        }

        public int FileGroupNumber { get; set; }

        public string FileName { get; set; }

        public string FilePath { get; set; }

        public List<SearchResultItem> Results { get; set; }
    }

    internal static class SearchResultFormatter
    {
        public static List<SearchResultGroup> GroupByFile(IEnumerable<SearchResultItem> results)
        {
            IEnumerable<SearchResultItem> safeResults = results ?? Enumerable.Empty<SearchResultItem>();
            List<SearchResultGroup> groups = new List<SearchResultGroup>();
            var groupedResults = safeResults
                .GroupBy(item => item.FilePath)
                .OrderBy(group => group.Min(item => item.SequenceNumber))
                .ToList();

            int fileGroupNumber = 1;

            foreach (var groupedResult in groupedResults)
            {
                SearchResultItem firstItem = groupedResult.First();
                SearchResultGroup group = new SearchResultGroup();
                group.FileGroupNumber = fileGroupNumber;
                group.FileName = firstItem.FileName;
                group.FilePath = firstItem.FilePath;
                group.Results = groupedResult.OrderBy(item => item.SequenceNumber).ToList();
                groups.Add(group);
                fileGroupNumber++;
            }

            return groups;
        }

        public static string BuildTextLog(SearchResponse response)
        {
            if (response == null)
            {
                throw new ArgumentNullException("response");
            }

            List<SearchResultGroup> groups = GroupByFile(response.Results);

            if (groups.Count == 0)
            {
                return "沒有命中結果。";
            }

            StringBuilder log = new StringBuilder();

            foreach (SearchResultGroup group in groups)
            {
                log.AppendLine("[" + group.FileGroupNumber + "] " + group.FileName);
                log.AppendLine("Path: " + group.FilePath);

                foreach (SearchResultItem item in group.Results)
                {
                    AppendOccurrence(log, item);
                }

                log.AppendLine();
            }

            return log.ToString().TrimEnd();
        }

        public static string BuildSummaryLog(SearchResponse response)
        {
            if (response == null)
            {
                throw new ArgumentNullException("response");
            }

            List<string> summaryLines = new List<string>();
            summaryLines.Add("Search completed");
            summaryLines.Add("Keywords: " + JoinValues(response.Summary.Keywords));
            summaryLines.Add("Expanded keywords: " + JoinValues(response.Summary.ExpandedKeywords));
            summaryLines.Add("Files scanned: " + response.Summary.TotalFilesScanned);
            summaryLines.Add("Matched files: " + response.Summary.MatchedFiles);
            summaryLines.Add("Match occurrences: " + response.Summary.TotalMatchOccurrences);
            summaryLines.Add("Failed files: " + response.Summary.FailedFiles);
            summaryLines.Add("HTML report: " + response.Summary.HtmlReportPath);

            if (response.Summary.FailedFilePaths.Count > 0)
            {
                summaryLines.Add(string.Empty);
                summaryLines.Add("Failed file paths:");

                foreach (string failedPath in response.Summary.FailedFilePaths)
                {
                    summaryLines.Add(failedPath);
                }
            }

            return string.Join(Environment.NewLine, summaryLines);
        }

        private static void AppendOccurrence(StringBuilder log, SearchResultItem item)
        {
            log.AppendLine("  Matched: " + item.MatchedKeyword);
            log.AppendLine("  Source keywords: " + string.Join(", ", item.SourceKeywords));
            log.AppendLine("  Snippet: " + item.Snippet);
            log.AppendLine();
        }

        private static string JoinValues(IList<string> values)
        {
            if (values == null || values.Count == 0)
            {
                return string.Empty;
            }

            return string.Join(", ", values);
        }
    }
}
