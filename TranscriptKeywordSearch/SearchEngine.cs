using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace TranscriptKeywordSearch
{
    internal static class SearchEngine
    {
        private static readonly StringComparer Comparer = StringComparer.OrdinalIgnoreCase;
        private const int MaxWildcardLength = 10;
        private static readonly Encoding[] CandidateEncodings = CreateCandidateEncodings();

        public static SearchResponse Execute(SearchRequest request)
        {
            if (request == null)
            {
                throw new ArgumentNullException("request");
            }

            List<string> keywords = ParseKeywords(request.RawKeywords);
            string folderPath = ValidateFolder(request.FolderPath);
            List<SynonymRule> rules = string.IsNullOrWhiteSpace(request.SynonymsPath)
                ? new List<SynonymRule>()
                : LoadSynonymRules(request.SynonymsPath);

            Dictionary<string, List<string>> expansionMap;
            List<string> expandedKeywords = ExpandKeywords(keywords, rules, out expansionMap);

            SearchResponse response = SearchFolder(expandedKeywords, folderPath, expansionMap);
            response.Summary.Keywords = keywords;
            response.Summary.ExpandedKeywords = expandedKeywords;
            return response;
        }

        public static List<string> ParseKeywords(string rawKeywords)
        {
            if (string.IsNullOrWhiteSpace(rawKeywords))
            {
                throw new SearchValidationException("請輸入至少一個關鍵字。");
            }

            string[] segments = rawKeywords.Split(new[] { "||" }, StringSplitOptions.None);
            List<string> keywords = DistinctPreserveOrder(
                segments
                    .Select(segment => segment == null ? string.Empty : segment.Trim())
                    .Where(segment => !string.IsNullOrWhiteSpace(segment)));

            if (keywords.Count == 0)
            {
                throw new SearchValidationException("關鍵字解析後為空，請重新輸入。");
            }

            foreach (string keyword in keywords)
            {
                ValidateKeywordPattern(keyword);
            }

            return keywords;
        }

        public static string ValidateFolder(string folderPath)
        {
            if (string.IsNullOrWhiteSpace(folderPath))
            {
                throw new SearchValidationException("請提供要搜尋的資料夾路徑。");
            }

            string fullPath;

            try
            {
                fullPath = Path.GetFullPath(folderPath.Trim());
            }
            catch (Exception ex)
            {
                throw new SearchValidationException("資料夾路徑格式不正確。", ex);
            }

            if (File.Exists(fullPath))
            {
                throw new SearchValidationException("指定路徑存在，但不是資料夾: " + fullPath);
            }

            if (!Directory.Exists(fullPath))
            {
                throw new SearchValidationException("指定的資料夾不存在: " + fullPath);
            }

            return fullPath;
        }

        public static List<SynonymRule> LoadSynonymRules(string jsonPath)
        {
            string validatedPath = ValidateSynonymPath(jsonPath);
            string jsonText;

            try
            {
                jsonText = File.ReadAllText(validatedPath, new UTF8Encoding(true, true));
            }
            catch (Exception ex)
            {
                throw new SearchValidationException("無法讀取同義詞規則檔: " + validatedPath, ex);
            }

            object rawObject;

            try
            {
                JavaScriptSerializer serializer = new JavaScriptSerializer();
                rawObject = serializer.DeserializeObject(jsonText);
            }
            catch (Exception ex)
            {
                throw new SearchValidationException("同義詞規則 JSON 格式錯誤。", ex);
            }

            return ValidateSynonymRules(rawObject);
        }

        public static List<string> ExpandKeywords(
            List<string> keywords,
            List<SynonymRule> rules,
            out Dictionary<string, List<string>> expansionMap)
        {
            List<string> expandedKeywords = new List<string>();
            expansionMap = new Dictionary<string, List<string>>(Comparer);

            List<SynonymRule> enabledRules = rules.Where(rule => rule.Enabled).ToList();

            foreach (string keyword in keywords)
            {
                SynonymRule matchedRule = enabledRules.FirstOrDefault(
                    rule => rule.Terms.Any(term => Comparer.Equals(term, keyword)));

                if (matchedRule == null)
                {
                    AddExpandedKeyword(expandedKeywords, expansionMap, keyword, keyword);
                    continue;
                }

                foreach (string term in matchedRule.Terms)
                {
                    AddExpandedKeyword(expandedKeywords, expansionMap, term, keyword);
                }
            }

            return expandedKeywords;
        }

        public static SearchResponse SearchFolder(
            List<string> expandedKeywords,
            string folderPath,
            Dictionary<string, List<string>> expansionMap)
        {
            SearchResponse response = new SearchResponse();
            List<string> textFiles = IterTextFiles(folderPath);
            HashSet<string> matchedFilePaths = new HashSet<string>(Comparer);
            int sequenceNumber = 1;

            response.Summary.TotalFilesScanned = textFiles.Count;

            foreach (string filePath in textFiles)
            {
                ReadTextResult readResult = ReadTextFile(filePath);

                if (!readResult.Success)
                {
                    response.Summary.FailedFiles++;
                    response.Summary.FailedFilePaths.Add(filePath);
                    continue;
                }

                List<MatchHit> hits = FindMatches(readResult.Content, expandedKeywords);

                if (hits.Count == 0)
                {
                    continue;
                }

                matchedFilePaths.Add(filePath);

                foreach (MatchHit hit in hits)
                {
                    SearchResultItem result = BuildResultItem(sequenceNumber, filePath, readResult.Content, hit, expansionMap);
                    response.Results.Add(result);
                    sequenceNumber++;
                }
            }

            response.Summary.MatchedFiles = matchedFilePaths.Count;
            response.Summary.TotalMatchOccurrences = response.Results.Count;
            return response;
        }

        public static List<string> IterTextFiles(string folderPath)
        {
            List<string> results = new List<string>();
            Stack<string> pendingFolders = new Stack<string>();
            pendingFolders.Push(folderPath);

            while (pendingFolders.Count > 0)
            {
                string currentFolder = pendingFolders.Pop();
                string[] childFolders;
                string[] childFiles;

                try
                {
                    childFolders = Directory.GetDirectories(currentFolder);
                    childFiles = Directory.GetFiles(currentFolder);
                }
                catch (Exception ex)
                {
                    throw new SearchValidationException("無法掃描資料夾: " + currentFolder, ex);
                }

                foreach (string childFolder in childFolders)
                {
                    pendingFolders.Push(childFolder);
                }

                foreach (string filePath in childFiles)
                {
                    if (Comparer.Equals(Path.GetExtension(filePath), ".txt"))
                    {
                        results.Add(filePath);
                    }
                }
            }

            results.Sort(Comparer);
            return results;
        }

        public static ReadTextResult ReadTextFile(string filePath)
        {
            foreach (Encoding encoding in CandidateEncodings)
            {
                try
                {
                    string content = File.ReadAllText(filePath, encoding);
                    return new ReadTextResult(true, content, null);
                }
                catch
                {
                }
            }

            return new ReadTextResult(false, null, "無法以支援的編碼讀取檔案。");
        }

        public static List<MatchHit> FindMatches(string content, List<string> keywords)
        {
            List<MatchHit> hits = new List<MatchHit>();

            for (int keywordOrder = 0; keywordOrder < keywords.Count; keywordOrder++)
            {
                string keyword = keywords[keywordOrder];
                List<MatchHit> keywordHits = IsWildcardKeyword(keyword)
                    ? FindWildcardMatches(content, keyword, keywordOrder)
                    : FindLiteralMatches(content, keyword, keywordOrder);

                hits.AddRange(keywordHits);
            }

            return hits
                .OrderBy(hit => hit.Index)
                .ThenBy(hit => hit.Order)
                .ToList();
        }

        private static List<MatchHit> FindLiteralMatches(string content, string keyword, int keywordOrder)
        {
            List<MatchHit> hits = new List<MatchHit>();
            int searchStartIndex = 0;

            while (searchStartIndex < content.Length)
            {
                int position = content.IndexOf(keyword, searchStartIndex, StringComparison.OrdinalIgnoreCase);

                if (position < 0)
                {
                    break;
                }

                string matchedText = content.Substring(position, keyword.Length);
                hits.Add(new MatchHit(keyword, matchedText, position, keywordOrder));
                searchStartIndex = position + 1;
            }

            return hits;
        }

        private static List<MatchHit> FindWildcardMatches(string content, string keyword, int keywordOrder)
        {
            List<MatchHit> hits = new List<MatchHit>();
            Regex regex = BuildWildcardRegex(keyword);
            int searchStartIndex = 0;

            while (searchStartIndex < content.Length)
            {
                Match match = regex.Match(content, searchStartIndex);

                if (!match.Success)
                {
                    break;
                }

                if (match.Length == 0)
                {
                    searchStartIndex = match.Index + 1;
                    continue;
                }

                hits.Add(new MatchHit(keyword, match.Value, match.Index, keywordOrder));
                searchStartIndex = match.Index + 1;
            }

            return hits;
        }

        private static Regex BuildWildcardRegex(string keyword)
        {
            string pattern = Regex.Escape(keyword).Replace("\\*", "[^\\r\\n]{0," + MaxWildcardLength + "}?");
            return new Regex(pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        }

        private static SearchResultItem BuildResultItem(
            int sequenceNumber,
            string filePath,
            string content,
            MatchHit hit,
            Dictionary<string, List<string>> expansionMap)
        {
            SearchResultItem result = new SearchResultItem();
            result.SequenceNumber = sequenceNumber;
            result.FileName = Path.GetFileName(filePath);
            result.FilePath = filePath;
            result.MatchedKeyword = hit.MatchedText;
            result.SourceKeywords = MapMatchToSourceKeywords(hit.SearchKeyword, expansionMap);
            result.MatchIndex = hit.Index;

            FillSnippetParts(result, content, hit.Index, hit.MatchedText.Length);
            return result;
        }

        private static List<string> MapMatchToSourceKeywords(
            string searchKeyword,
            Dictionary<string, List<string>> expansionMap)
        {
            List<string> mappedKeywords;

            if (expansionMap.TryGetValue(searchKeyword, out mappedKeywords))
            {
                return new List<string>(mappedKeywords);
            }

            return new List<string> { searchKeyword };
        }

        private static void FillSnippetParts(SearchResultItem result, string content, int matchIndex, int matchLength)
        {
            const int ContextLength = 20;

            int beforeStartIndex = Math.Max(0, matchIndex - ContextLength);
            int beforeLength = matchIndex - beforeStartIndex;
            int afterStartIndex = matchIndex + matchLength;
            int afterLength = Math.Min(ContextLength, Math.Max(0, content.Length - afterStartIndex));

            result.ContextBefore = NormalizeSnippetPart(content.Substring(beforeStartIndex, beforeLength));
            result.MatchedText = NormalizeSnippetPart(content.Substring(matchIndex, matchLength));
            result.ContextAfter = NormalizeSnippetPart(content.Substring(afterStartIndex, afterLength));
            result.HasLeadingEllipsis = beforeStartIndex > 0;
            result.HasTrailingEllipsis = afterStartIndex + afterLength < content.Length;
        }

        private static string NormalizeSnippetPart(string value)
        {
            string normalized = value
                .Replace("\r\n", " ")
                .Replace('\r', ' ')
                .Replace('\n', ' ')
                .Replace('\t', ' ');

            while (normalized.Contains("  "))
            {
                normalized = normalized.Replace("  ", " ");
            }

            return normalized;
        }

        private static string ValidateSynonymPath(string jsonPath)
        {
            if (string.IsNullOrWhiteSpace(jsonPath))
            {
                throw new SearchValidationException("同義詞規則檔路徑不可為空白。");
            }

            string fullPath;

            try
            {
                fullPath = Path.GetFullPath(jsonPath.Trim());
            }
            catch (Exception ex)
            {
                throw new SearchValidationException("同義詞規則檔路徑格式不正確。", ex);
            }

            if (!File.Exists(fullPath))
            {
                throw new SearchValidationException("指定的同義詞規則檔不存在: " + fullPath);
            }

            if (!Comparer.Equals(Path.GetExtension(fullPath), ".json"))
            {
                throw new SearchValidationException("同義詞規則檔必須為 .json。");
            }

            return fullPath;
        }

        private static List<SynonymRule> ValidateSynonymRules(object rawObject)
        {
            object[] rawRules = rawObject as object[];

            if (rawRules == null)
            {
                throw new SearchValidationException("同義詞規則 JSON 根節點必須為陣列。");
            }

            List<SynonymRule> rules = new List<SynonymRule>();

            for (int ruleIndex = 0; ruleIndex < rawRules.Length; ruleIndex++)
            {
                Dictionary<string, object> rawRule = rawRules[ruleIndex] as Dictionary<string, object>;

                if (rawRule == null)
                {
                    throw new SearchValidationException("同義詞規則第 " + (ruleIndex + 1) + " 筆格式不正確，必須為物件。");
                }

                if (!rawRule.ContainsKey("group_name"))
                {
                    throw new SearchValidationException("同義詞規則第 " + (ruleIndex + 1) + " 筆缺少 group_name。");
                }

                if (!rawRule.ContainsKey("enabled"))
                {
                    throw new SearchValidationException("同義詞規則第 " + (ruleIndex + 1) + " 筆缺少 enabled。");
                }

                if (!rawRule.ContainsKey("terms"))
                {
                    throw new SearchValidationException("同義詞規則第 " + (ruleIndex + 1) + " 筆缺少 terms。");
                }

                string groupName = rawRule["group_name"] as string;

                if (string.IsNullOrWhiteSpace(groupName))
                {
                    throw new SearchValidationException("同義詞規則第 " + (ruleIndex + 1) + " 筆的 group_name 不可為空。");
                }

                object enabledObject = rawRule["enabled"];

                if (!(enabledObject is bool))
                {
                    throw new SearchValidationException("同義詞規則第 " + (ruleIndex + 1) + " 筆的 enabled 必須為布林值。");
                }

                object[] rawTerms = rawRule["terms"] as object[];

                if (rawTerms == null)
                {
                    throw new SearchValidationException("同義詞規則第 " + (ruleIndex + 1) + " 筆的 terms 必須為字串陣列。");
                }

                List<string> normalizedTerms = NormalizeTerms(rawTerms, ruleIndex + 1);

                if (normalizedTerms.Count < 2)
                {
                    throw new SearchValidationException("同義詞規則第 " + (ruleIndex + 1) + " 筆的 terms 至少需要 2 個有效詞彙。");
                }

                string remark = string.Empty;

                if (rawRule.ContainsKey("remark") && rawRule["remark"] != null)
                {
                    remark = rawRule["remark"] as string;

                    if (remark == null)
                    {
                        throw new SearchValidationException("同義詞規則第 " + (ruleIndex + 1) + " 筆的 remark 必須為字串。");
                    }

                    remark = remark.Trim();
                }

                SynonymRule rule = new SynonymRule();
                rule.GroupName = groupName.Trim();
                rule.Enabled = (bool)enabledObject;
                rule.Terms = normalizedTerms;
                rule.Remark = remark;

                rules.Add(rule);
            }

            ValidateCrossGroupConflicts(rules);
            return rules;
        }

        private static void ValidateCrossGroupConflicts(List<SynonymRule> rules)
        {
            Dictionary<string, string> ownerMap = new Dictionary<string, string>(Comparer);

            foreach (SynonymRule rule in rules.Where(item => item.Enabled))
            {
                foreach (string term in rule.Terms)
                {
                    string existingGroupName;

                    if (ownerMap.TryGetValue(term, out existingGroupName))
                    {
                        throw new SearchValidationException(
                            "同一詞彙不得同時出現在多個啟用中的群組: " + term +
                            "（" + existingGroupName + " / " + rule.GroupName + "）");
                    }

                    ownerMap[term] = rule.GroupName;
                }
            }
        }

        private static List<string> NormalizeTerms(object[] rawTerms, int ruleNumber)
        {
            List<string> normalizedTerms = new List<string>();
            HashSet<string> seenTerms = new HashSet<string>(Comparer);

            foreach (object rawTerm in rawTerms)
            {
                string term = rawTerm as string;

                if (term == null)
                {
                    throw new SearchValidationException("同義詞規則第 " + ruleNumber + " 筆的 terms 僅能包含字串。");
                }

                string trimmed = term.Trim();

                if (string.IsNullOrWhiteSpace(trimmed))
                {
                    continue;
                }

                if (seenTerms.Add(trimmed))
                {
                    normalizedTerms.Add(trimmed);
                }
            }

            return normalizedTerms;
        }

        private static void AddExpandedKeyword(
            List<string> expandedKeywords,
            Dictionary<string, List<string>> expansionMap,
            string expandedKeyword,
            string sourceKeyword)
        {
            if (!expandedKeywords.Any(keyword => Comparer.Equals(keyword, expandedKeyword)))
            {
                expandedKeywords.Add(expandedKeyword);
            }

            List<string> mappedSources;

            if (!expansionMap.TryGetValue(expandedKeyword, out mappedSources))
            {
                mappedSources = new List<string>();
                expansionMap[expandedKeyword] = mappedSources;
            }

            if (!mappedSources.Any(keyword => Comparer.Equals(keyword, sourceKeyword)))
            {
                mappedSources.Add(sourceKeyword);
            }
        }

        private static List<string> DistinctPreserveOrder(IEnumerable<string> values)
        {
            List<string> results = new List<string>();
            HashSet<string> seen = new HashSet<string>(Comparer);

            foreach (string value in values)
            {
                if (seen.Add(value))
                {
                    results.Add(value);
                }
            }

            return results;
        }

        private static void ValidateKeywordPattern(string keyword)
        {
            if (!IsWildcardKeyword(keyword))
            {
                return;
            }

            string literalPart = keyword.Replace("*", string.Empty).Trim();

            if (literalPart.Length == 0)
            {
                throw new SearchValidationException("模糊搜尋關鍵字不可只包含 *。");
            }
        }

        private static bool IsWildcardKeyword(string keyword)
        {
            return keyword.IndexOf('*') >= 0;
        }

        private static Encoding[] CreateCandidateEncodings()
        {
            return new[]
            {
                new UTF8Encoding(true, true),
                new UTF8Encoding(false, true),
                Encoding.GetEncoding(950, EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback),
                Encoding.GetEncoding("big5", EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback),
            };
        }

        internal sealed class ReadTextResult
        {
            public ReadTextResult(bool success, string content, string errorMessage)
            {
                Success = success;
                Content = content;
                ErrorMessage = errorMessage;
            }

            public bool Success { get; private set; }

            public string Content { get; private set; }

            public string ErrorMessage { get; private set; }
        }

        public sealed class MatchHit
        {
            public MatchHit(string searchKeyword, string matchedText, int index, int order)
            {
                SearchKeyword = searchKeyword;
                MatchedText = matchedText;
                Index = index;
                Order = order;
            }

            public string SearchKeyword { get; private set; }

            public string MatchedText { get; private set; }

            public int Index { get; private set; }

            public int Order { get; private set; }
        }
    }
}

