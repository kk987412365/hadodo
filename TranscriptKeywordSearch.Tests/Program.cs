using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TranscriptKeywordSearch;

namespace TranscriptKeywordSearch.Tests
{
    internal static class Program
    {
        private static int passedCount;
        private static int failedCount;

        private static int Main()
        {
            RunTest("ParseKeywords trims and deduplicates", ParseKeywords_TrimsAndDeduplicates);
            RunTest("ParseKeywords rejects wildcard-only pattern", ParseKeywords_RejectsWildcardOnlyPattern);
            RunTest("ExpandKeywords supports enabled bidirectional synonyms", ExpandKeywords_SupportsEnabledBidirectionalSynonyms);
            RunTest("FindMatches supports wildcard within ten characters", FindMatches_SupportsWildcardWithinTenCharacters);
            RunTest("Execute counts repeated matches and maps source keyword", Execute_CountsRepeatedMatchesAndMapsSourceKeyword);
            RunTest("GroupByFile keeps one header per file", GroupByFile_KeepsOneHeaderPerFile);
            RunTest("HtmlReportBuilder outputs grouped report with red highlight", HtmlReportBuilder_OutputsGroupedReportWithRedHighlight);

            Console.WriteLine();
            Console.WriteLine("Passed: " + passedCount);
            Console.WriteLine("Failed: " + failedCount);
            return failedCount == 0 ? 0 : 1;
        }

        private static void RunTest(string name, Action testAction)
        {
            try
            {
                testAction();
                passedCount++;
                Console.WriteLine("[PASS] " + name);
            }
            catch (Exception ex)
            {
                failedCount++;
                Console.WriteLine("[FAIL] " + name);
                Console.WriteLine(ex.Message);
            }
        }

        private static void ParseKeywords_TrimsAndDeduplicates()
        {
            List<string> keywords = SearchEngine.ParseKeywords(" 理專 || 開戶 || 理專 ||   ");
            AssertSequenceEqual(new[] { "理專", "開戶" }, keywords, "關鍵字解析結果不正確。");
        }

        private static void ParseKeywords_RejectsWildcardOnlyPattern()
        {
            AssertThrows<SearchValidationException>(
                () => SearchEngine.ParseKeywords("* || 理專"),
                "模糊搜尋關鍵字不可只包含 *。",
                "未正確拒絕只有 * 的模糊搜尋條件。");
        }

        private static void ExpandKeywords_SupportsEnabledBidirectionalSynonyms()
        {
            List<SynonymRule> rules = new List<SynonymRule>
            {
                new SynonymRule
                {
                    GroupName = "理專群",
                    Enabled = true,
                    Terms = new List<string> { "理專", "理財專員", "理財人員" }
                },
                new SynonymRule
                {
                    GroupName = "停用群",
                    Enabled = false,
                    Terms = new List<string> { "基金", "共同基金" }
                }
            };

            Dictionary<string, List<string>> expansionMap;
            List<string> expanded = SearchEngine.ExpandKeywords(new List<string> { "理財專員" }, rules, out expansionMap);

            AssertSequenceEqual(new[] { "理專", "理財專員", "理財人員" }, expanded, "同義詞展開結果不正確。");
            AssertTrue(expansionMap.ContainsKey("理專"), "展開映射缺少理專。");
            AssertSequenceEqual(new[] { "理財專員" }, expansionMap["理專"], "來源關鍵字映射不正確。");
        }

        private static void FindMatches_SupportsWildcardWithinTenCharacters()
        {
            List<SearchEngine.MatchHit> hits = SearchEngine.FindMatches(
                "理專|理財專|理1234567890專|理12345678901專",
                new List<string> { "理*專" });

            AssertEqual(3, hits.Count, "模糊搜尋命中次數不正確。");
            AssertSequenceEqual(
                new[] { "理專", "理財專", "理1234567890專" },
                hits.Select(hit => hit.MatchedText),
                "模糊搜尋應只命中 0 到 10 個字內的結果。");
            AssertTrue(hits.All(hit => hit.SearchKeyword == "理*專"), "模糊搜尋的來源查詢詞不正確。");
        }

        private static void Execute_CountsRepeatedMatchesAndMapsSourceKeyword()
        {
            string tempDir = CreateTempDirectory();

            try
            {
                string textPath = Path.Combine(tempDir, "A.txt");
                string jsonPath = Path.Combine(tempDir, "synonyms.json");

                File.WriteAllText(textPath, "理專甲理專乙理專丙", new UTF8Encoding(true));
                File.WriteAllText(
                    jsonPath,
                    "[{\"group_name\":\"理專群\",\"enabled\":true,\"terms\":[\"理專\",\"理財專員\",\"理財人員\"],\"remark\":\"\"}]",
                    new UTF8Encoding(true));

                SearchRequest request = new SearchRequest();
                request.RawKeywords = "理財專員";
                request.FolderPath = tempDir;
                request.SynonymsPath = jsonPath;

                SearchResponse response = SearchEngine.Execute(request);

                AssertEqual(3, response.Results.Count, "重複命中次數不正確。");
                AssertEqual(1, response.Summary.MatchedFiles, "命中檔案數不正確。");
                AssertEqual(3, response.Summary.TotalMatchOccurrences, "總命中次數不正確。");
                AssertTrue(response.Results.All(item => item.MatchedKeyword == "理專"), "實際命中關鍵字應為理專。");
                AssertTrue(response.Results.All(item => item.SourceKeywords.Count == 1 && item.SourceKeywords[0] == "理財專員"), "原始關鍵字映射不正確。");
            }
            finally
            {
                DeleteDirectory(tempDir);
            }
        }

        private static void GroupByFile_KeepsOneHeaderPerFile()
        {
            List<SearchResultItem> results = new List<SearchResultItem>
            {
                CreateResult(1, "B.txt", @"E:\data\B.txt", "理專", new[] { "理專" }, "...理專..."),
                CreateResult(2, "B.txt", @"E:\data\B.txt", "理財專員", new[] { "理專" }, "...理財專員..."),
                CreateResult(3, "C.txt", @"E:\data\C.txt", "開戶", new[] { "開戶" }, "...開戶...")
            };

            List<SearchResultGroup> groups = SearchResultFormatter.GroupByFile(results);
            string log = SearchResultFormatter.BuildTextLog(new SearchResponse { Results = results, Summary = new SearchSummary() });

            AssertEqual(2, groups.Count, "檔案分組數量不正確。");
            AssertEqual(2, groups[0].Results.Count, "第一個檔案的命中筆數不正確。");
            AssertEqual(1, CountOccurrences(log, "[1] B.txt"), "同一檔案標題不應重複出現。");
        }

        private static void HtmlReportBuilder_OutputsGroupedReportWithRedHighlight()
        {
            string tempDir = CreateTempDirectory();

            try
            {
                string filePath = Path.Combine(tempDir, "B.txt");
                File.WriteAllText(filePath, "測試內容", new UTF8Encoding(true));

                SearchResponse response = new SearchResponse();
                response.Summary.Keywords.Add("理專");
                response.Summary.ExpandedKeywords.Add("理專");
                response.Summary.TotalFilesScanned = 1;
                response.Summary.MatchedFiles = 1;
                response.Summary.TotalMatchOccurrences = 2;

                response.Results.Add(CreateDetailedResult(1, filePath, "理專", new[] { "理專" }, "前文甲", "理專", "後文乙"));
                response.Results.Add(CreateDetailedResult(2, filePath, "理財專員", new[] { "理專" }, "前文丙", "理財專員", "後文丁"));

                string reportPath = HtmlReportBuilder.SaveReport(response, Path.Combine(tempDir, "reports"));
                string html = File.ReadAllText(reportPath, Encoding.UTF8);
                string fileUrl = new Uri(filePath).AbsoluteUri;

                AssertTrue(File.Exists(reportPath), "HTML 報表未產出。");
                AssertEqual(1, CountOccurrences(html, "class=\"file-title\""), "同一檔案在 HTML 中不應重複建立標題卡片。");
                AssertTrue(html.Contains("<span class=\"matched-text\">理專</span>"), "HTML 未以紅字標示命中關鍵字。");
                AssertTrue(html.Contains(fileUrl), "HTML 缺少可點擊的原始檔路徑。");
            }
            finally
            {
                DeleteDirectory(tempDir);
            }
        }

        private static SearchResultItem CreateResult(int sequence, string fileName, string filePath, string matchedKeyword, IEnumerable<string> sourceKeywords, string snippet)
        {
            SearchResultItem item = new SearchResultItem();
            item.SequenceNumber = sequence;
            item.FileName = fileName;
            item.FilePath = filePath;
            item.MatchedKeyword = matchedKeyword;
            item.SourceKeywords = sourceKeywords.ToList();
            ApplySnippet(item, snippet);
            return item;
        }

        private static SearchResultItem CreateDetailedResult(int sequence, string filePath, string matchedKeyword, IEnumerable<string> sourceKeywords, string contextBefore, string matchedText, string contextAfter)
        {
            SearchResultItem item = new SearchResultItem();
            item.SequenceNumber = sequence;
            item.FileName = Path.GetFileName(filePath);
            item.FilePath = filePath;
            item.MatchedKeyword = matchedKeyword;
            item.SourceKeywords = sourceKeywords.ToList();
            item.ContextBefore = contextBefore;
            item.MatchedText = matchedText;
            item.ContextAfter = contextAfter;
            return item;
        }

        private static void ApplySnippet(SearchResultItem item, string snippet)
        {
            string normalized = snippet ?? string.Empty;
            string trimmed = normalized.Trim('.');
            item.HasLeadingEllipsis = normalized.StartsWith("...", StringComparison.Ordinal);
            item.HasTrailingEllipsis = normalized.EndsWith("...", StringComparison.Ordinal);
            item.ContextBefore = string.Empty;
            item.MatchedText = trimmed;
            item.ContextAfter = string.Empty;
        }

        private static string CreateTempDirectory()
        {
            string path = Path.Combine(Path.GetTempPath(), "TranscriptKeywordSearchTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(path);
            return path;
        }

        private static void DeleteDirectory(string path)
        {
            if (!string.IsNullOrWhiteSpace(path) && Directory.Exists(path))
            {
                Directory.Delete(path, true);
            }
        }

        private static int CountOccurrences(string text, string pattern)
        {
            int count = 0;
            int index = 0;

            while (true)
            {
                index = text.IndexOf(pattern, index, StringComparison.Ordinal);

                if (index < 0)
                {
                    return count;
                }

                count++;
                index += pattern.Length;
            }
        }

        private static void AssertEqual<T>(T expected, T actual, string message)
        {
            if (!object.Equals(expected, actual))
            {
                throw new InvalidOperationException(message + " Expected: " + expected + ", Actual: " + actual);
            }
        }

        private static void AssertTrue(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }

        private static void AssertSequenceEqual<T>(IEnumerable<T> expected, IEnumerable<T> actual, string message)
        {
            T[] expectedArray = expected.ToArray();
            T[] actualArray = actual.ToArray();

            if (expectedArray.Length != actualArray.Length)
            {
                throw new InvalidOperationException(message + " Expected length: " + expectedArray.Length + ", Actual length: " + actualArray.Length);
            }

            for (int i = 0; i < expectedArray.Length; i++)
            {
                if (!object.Equals(expectedArray[i], actualArray[i]))
                {
                    throw new InvalidOperationException(message + " Difference at index " + i + ". Expected: " + expectedArray[i] + ", Actual: " + actualArray[i]);
                }
            }
        }

        private static void AssertThrows<TException>(Action action, string expectedMessage, string failureMessage)
            where TException : Exception
        {
            try
            {
                action();
            }
            catch (TException ex)
            {
                if (!string.Equals(expectedMessage, ex.Message, StringComparison.Ordinal))
                {
                    throw new InvalidOperationException(failureMessage + " 錯誤訊息不符。Expected: " + expectedMessage + ", Actual: " + ex.Message);
                }

                return;
            }

            throw new InvalidOperationException(failureMessage + " 未拋出預期例外。");
        }
    }
}
