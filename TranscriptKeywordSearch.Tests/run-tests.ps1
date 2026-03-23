param(
    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Release"
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$rootDir = Split-Path -Parent $scriptDir
$outputDir = Join-Path $scriptDir ("bin\" + $Configuration)
$cscPath = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"

if (-not (Test-Path $cscPath)) {
    throw "找不到 C# 編譯器: $cscPath"
}

New-Item -ItemType Directory -Force -Path $outputDir | Out-Null

$sourceFiles = @(
    (Join-Path $rootDir "TranscriptKeywordSearch\SearchEngine.cs"),
    (Join-Path $rootDir "TranscriptKeywordSearch\SearchModels.cs"),
    (Join-Path $rootDir "TranscriptKeywordSearch\SearchResultFormatter.cs"),
    (Join-Path $rootDir "TranscriptKeywordSearch\HtmlReportBuilder.cs"),
    (Join-Path $scriptDir "Program.cs")
)

$testExePath = Join-Path $outputDir "TranscriptKeywordSearch.Tests.exe"
$compilerArguments = @(
    "/nologo",
    "/target:exe",
    "/platform:anycpu",
    "/optimize+",
    ("/out:" + $testExePath),
    "/r:System.dll",
    "/r:System.Core.dll",
    "/r:System.Web.Extensions.dll"
) + $sourceFiles

& $cscPath @compilerArguments

if ($LASTEXITCODE -ne 0) {
    throw "單元測試編譯失敗。"
}

& $testExePath

if ($LASTEXITCODE -ne 0) {
    throw "單元測試失敗。"
}

Write-Host ("Unit tests passed: " + $testExePath)
