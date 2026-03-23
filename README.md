# 錄音文字檔關鍵字搜尋工具

本專案為 `C# Windows Forms` 桌面工具，用於遞迴搜尋資料夾中的 `.txt` 錄音文字檔，支援 `synonyms.json` 同義詞展開、`*` 萬用字元模糊搜尋，並同時輸出畫面文字結果與 HTML 報表。

詳細規格請參考 [實作規格書.md](./實作規格書.md)。

## 功能摘要

- 支援以 `||` 分隔多個關鍵字
- 支援以 `*` 作為模糊搜尋萬用字元，例如 `理*專`
- `*` 代表 `0` 到 `10` 個字元
- 遞迴掃描指定資料夾及其子資料夾中的 `.txt`
- 支援 `enabled = true` 的同義詞群組雙向展開
- 同一檔案內的重複命中會逐筆列出
- 畫面結果以純文字 log 顯示，不使用表格
- 每次搜尋都會另外輸出一份 HTML 報表
- HTML 報表中的命中關鍵字以紅字標示
- HTML 報表中的檔名與完整路徑可點擊開啟原始檔
- 具備多編碼容錯讀取能力：`utf-8-sig`、`utf-8`、`cp950`、`big5`
- 附可離線執行的 unit test 測試腳本

## 執行環境

- Windows
- .NET Framework 4.8
- PowerShell

## 專案結構

```text
hadodo/
  README.md
  實作規格書.md
  TranscriptKeywordSearch/
    Program.cs
    MainForm.cs
    SearchEngine.cs
    SearchModels.cs
    SearchResultFormatter.cs
    HtmlReportBuilder.cs
    build.ps1
    synonyms.json
  TranscriptKeywordSearch.Tests/
    Program.cs
    run-tests.ps1
```

## 建置方式

在專案根目錄執行：

```powershell
powershell -ExecutionPolicy Bypass -File .\TranscriptKeywordSearch\build.ps1
```

建置成功後，執行檔位置為：

```text
TranscriptKeywordSearch\bin\Release\TranscriptKeywordSearch.exe
```

## 使用方式

1. 啟動 `TranscriptKeywordSearch.exe`
2. 在 `關鍵字` 輸入查詢詞，多個關鍵字以 `||` 分隔
3. 可直接輸入模糊搜尋，例如 `理*專`
4. 選擇 `資料夾路徑`
5. 如需同義詞規則，選擇 `同義詞 JSON`
6. 按下 `開始搜尋`

補充：

- 若執行檔同目錄存在 `synonyms.json`，畫面會自動帶入該路徑
- 若未提供 `synonyms.json`，則只用原始關鍵字搜尋

## 同義詞規則

`synonyms.json` 範例：

```json
[
  {
    "group_name": "理專群",
    "enabled": true,
    "terms": ["理專", "理財專員", "理財人員"],
    "remark": "常用稱呼"
  }
]
```

規則說明：

- `enabled = true` 才會參與搜尋展開
- 若查詢詞出現在某群組內，會展開整組 `terms`
- 同義詞展開為雙向
- 同一詞彙不得同時存在於多個啟用中的群組

例如：

- 查詢 `理專`，可命中 `理財專員`
- 查詢 `理財專員`，也可命中 `理專`

## 模糊搜尋

模糊搜尋使用 `*` 作為萬用字元。

規則：

- `*` 代表 `0` 到 `10` 個字元
- 可與一般文字混用，例如 `理*專`
- `理*專` 可命中 `理專`、`理財專`、`理1234567890專`
- 若 `理` 與 `專` 中間超過 `10` 個字元，則不命中
- 不能只輸入 `*`，例如單獨輸入 `*` 會直接報錯

## 搜尋結果輸出

### 1. 畫面文字結果

畫面中的 `命中結果` 區塊採純文字 log 顯示：

- 依檔案分組
- 同一檔案只顯示一次檔名與路徑
- 該檔案下所有命中逐筆列出
- 同一關鍵字出現 5 次，就列出 5 筆

範例：

```text
[1] B.txt
Path: E:\data\B.txt
  Matched: 理財專員
  Source keywords: 理專
  Snippet: ...待中、侍郎郭攸之、費禕、董允理財專員等[4]，此皆良實...

  Matched: 辦戶頭
  Source keywords: 開戶
  Snippet: ...至於斟酌損益辦戶頭，進盡忠言，則攸之、禕、允之任也...
```

### 2. HTML 報表

每次搜尋完成後，系統會額外輸出一份 HTML 報表到：

```text
TranscriptKeywordSearch\bin\Release\reports\search_results_yyyyMMdd_HHmmss_fff.html
```

HTML 報表特性：

- 依檔案分組
- 命中關鍵字以紅字高亮
- 檔名可點擊開啟原始檔
- 完整路徑可點擊開啟原始檔

## 搜尋摘要

畫面中的 `搜尋摘要` 會列出：

- 原始查詢關鍵字
- 展開後的實際搜尋詞
- 掃描檔案數
- 命中檔案數
- 總命中次數
- 失敗檔案數
- HTML 報表輸出路徑

## Unit Test

本專案附一套可離線執行的核心邏輯 unit test，測試範圍包含：

- 關鍵字解析與去重
- `enabled` 同義詞群組的雙向展開
- `*` 模糊搜尋與 10 字限制
- 重複命中次數統計
- 依檔案分組的文字 log 輸出
- HTML 報表的分組、連結與紅字高亮

### 執行方式

在專案根目錄執行：

```powershell
powershell -ExecutionPolicy Bypass -File .\TranscriptKeywordSearch.Tests\run-tests.ps1
```

測試成功時，會輸出類似：

```text
[PASS] ParseKeywords trims and deduplicates
[PASS] ParseKeywords rejects wildcard-only pattern
[PASS] ExpandKeywords supports enabled bidirectional synonyms
[PASS] FindMatches supports wildcard within ten characters
[PASS] Execute counts repeated matches and maps source keyword
[PASS] GroupByFile keeps one header per file
[PASS] HtmlReportBuilder outputs grouped report with red highlight

Passed: 7
Failed: 0
```

測試執行檔輸出位置為：

```text
TranscriptKeywordSearch.Tests\bin\Release\TranscriptKeywordSearch.Tests.exe
```

## 注意事項

- 本版僅支援 `.txt` 搜尋
- 本版不支援 AND / NOT / Regex
- 個別檔案讀取失敗不會中止整體搜尋
- 若 `TranscriptKeywordSearch.exe` 正在執行中，重新 build 可能因檔案被占用而失敗
- unit test 目前聚焦核心搜尋邏輯，不包含 WinForms UI 自動化測試
