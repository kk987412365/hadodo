param(
    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Release"
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$outputDir = Join-Path $scriptDir ("bin\" + $Configuration)
$cscPath = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"

if (-not (Test-Path $cscPath)) {
    throw "找不到 C# 編譯器: $cscPath"
}

New-Item -ItemType Directory -Force -Path $outputDir | Out-Null

$sourceFiles = @(
    (Join-Path $scriptDir "Program.cs"),
    (Join-Path $scriptDir "MainForm.cs"),
    (Join-Path $scriptDir "SearchEngine.cs"),
    (Join-Path $scriptDir "SearchModels.cs"),
    (Join-Path $scriptDir "SearchResultFormatter.cs"),
    (Join-Path $scriptDir "HtmlReportBuilder.cs")
)

$compilerArguments = @(
    "/nologo",
    "/target:winexe",
    "/platform:anycpu",
    "/optimize+",
    ("/out:" + (Join-Path $outputDir "TranscriptKeywordSearch.exe")),
    "/r:System.dll",
    "/r:System.Core.dll",
    "/r:System.Drawing.dll",
    "/r:System.Windows.Forms.dll",
    "/r:System.Web.Extensions.dll"
) + $sourceFiles

& $cscPath @compilerArguments

if ($LASTEXITCODE -ne 0) {
    throw "編譯失敗。"
}

Write-Host ("Build succeeded: " + (Join-Path $outputDir "TranscriptKeywordSearch.exe"))
