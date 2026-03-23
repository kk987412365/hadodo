using System;
using System.Collections.Generic;

namespace TranscriptKeywordSearch
{
    public sealed class SearchRequest
    {
        public SearchRequest()
        {
            RawKeywords = string.Empty;
            FolderPath = string.Empty;
            SynonymsPath = string.Empty;
        }

        public string RawKeywords { get; set; }

        public string FolderPath { get; set; }

        public string SynonymsPath { get; set; }
    }

    public sealed class SynonymRule
    {
        public SynonymRule()
        {
            GroupName = string.Empty;
            Remark = string.Empty;
            Terms = new List<string>();
        }

        public string GroupName { get; set; }

        public bool Enabled { get; set; }

        public List<string> Terms { get; set; }

        public string Remark { get; set; }
    }

    public sealed class SearchResultItem
    {
        public SearchResultItem()
        {
            FileName = string.Empty;
            FilePath = string.Empty;
            MatchedKeyword = string.Empty;
            MatchedText = string.Empty;
            ContextBefore = string.Empty;
            ContextAfter = string.Empty;
            SourceKeywords = new List<string>();
        }

        public int SequenceNumber { get; set; }

        public string FileName { get; set; }

        public string FilePath { get; set; }

        public string MatchedKeyword { get; set; }

        public List<string> SourceKeywords { get; set; }

        public string ContextBefore { get; set; }

        public string MatchedText { get; set; }

        public string ContextAfter { get; set; }

        public bool HasLeadingEllipsis { get; set; }

        public bool HasTrailingEllipsis { get; set; }

        public int MatchIndex { get; set; }

        public string Snippet
        {
            get
            {
                return (HasLeadingEllipsis ? "..." : string.Empty) +
                    ContextBefore +
                    MatchedText +
                    ContextAfter +
                    (HasTrailingEllipsis ? "..." : string.Empty);
            }
        }
    }

    public sealed class SearchSummary
    {
        public SearchSummary()
        {
            Keywords = new List<string>();
            ExpandedKeywords = new List<string>();
            FailedFilePaths = new List<string>();
            HtmlReportPath = string.Empty;
        }

        public int TotalFilesScanned { get; set; }

        public int MatchedFiles { get; set; }

        public int FailedFiles { get; set; }

        public int TotalMatchOccurrences { get; set; }

        public List<string> Keywords { get; set; }

        public List<string> ExpandedKeywords { get; set; }

        public List<string> FailedFilePaths { get; set; }

        public string HtmlReportPath { get; set; }
    }

    public sealed class SearchResponse
    {
        public SearchResponse()
        {
            Results = new List<SearchResultItem>();
            Summary = new SearchSummary();
        }

        public List<SearchResultItem> Results { get; set; }

        public SearchSummary Summary { get; set; }
    }

    public sealed class SearchValidationException : Exception
    {
        public SearchValidationException(string message)
            : base(message)
        {
        }

        public SearchValidationException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
