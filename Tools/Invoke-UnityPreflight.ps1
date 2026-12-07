[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'

$projectRoot = Split-Path -Parent $PSScriptRoot
$projectVersionPath = Join-Path $projectRoot 'ProjectSettings\ProjectVersion.txt'
$versionMatch = [regex]::Match([IO.File]::ReadAllText($projectVersionPath), '(?m)^m_EditorVersion:\s*(\S+)')

if (-not $versionMatch.Success) {
	throw "Unity version was not found in '$projectVersionPath'."
}

$editorVersion = $versionMatch.Groups[1].Value
$unityCommand = Get-Command 'unity' -ErrorAction Stop
$runDirectory = Join-Path $projectRoot ('Logs\Preflight\' + (Get-Date -Format 'yyyyMMdd-HHmmss-fff'))
New-Item -ItemType Directory -Path $runDirectory | Out-Null

$testOutputPath = Join-Path $runDirectory 'editmode-results.txt'
$validationOutputPath = Join-Path $runDirectory 'gamedata-cli-output.txt'
$summaryPath = Join-Path $runDirectory 'summary.txt'
$validatorReportPath = Join-Path $projectRoot 'Library\LifeSim\GameDataValidation.txt'

$testArguments = @(
	'command',
	'--project-path',
	$projectRoot,
	'test',
	'run'
)

Write-Output "Running EditMode tests in the open Unity $editorVersion Editor."
$ErrorActionPreference = 'Continue'
try {
	$testOutput = & $unityCommand.Source @testArguments
	$testExitCode = $LASTEXITCODE
} finally {
	$ErrorActionPreference = 'Stop'
}

$testOutputLines = @($testOutput | ForEach-Object { [string] $_ })
[IO.File]::WriteAllLines($testOutputPath, $testOutputLines)
$testRows = @($testOutputLines | Where-Object { $_ -match '\s(Passed|Failed|Skipped|Inconclusive)\s' })
$testCount = $testRows.Count
$failedTestCount = @($testRows | Where-Object { $_ -match '\sFailed\s' }).Count

if ($testCount -eq 0 -or $failedTestCount -gt 0) {
	$testExitCode = 1
}

$validationArguments = @(
	'command',
	'--project-path',
	$projectRoot,
	'content',
	'validate_gamedata'
)

Write-Output 'Running the full GameData validator in the open Editor.'
$validationStartedAt = [DateTime]::UtcNow
$ErrorActionPreference = 'Continue'
try {
	$validationOutput = & $unityCommand.Source @validationArguments
	$validationExitCode = $LASTEXITCODE
} finally {
	$ErrorActionPreference = 'Stop'
}

$validationOutputLines = @($validationOutput | ForEach-Object { [string] $_ })
[IO.File]::WriteAllLines($validationOutputPath, $validationOutputLines)

if (-not (Test-Path -LiteralPath $validatorReportPath) -or [IO.File]::GetLastWriteTimeUtc($validatorReportPath) -lt $validationStartedAt) {
	$validationExitCode = 1
	$validatorReportCopyPath = 'NOT CREATED'
} else {
	$validatorReportCopyPath = Join-Path $runDirectory 'gamedata-validation.txt'
	Copy-Item -LiteralPath $validatorReportPath -Destination $validatorReportCopyPath
}

$testStatus = if ($testExitCode -eq 0) { 'PASS' } else { 'FAIL' }
$validationStatus = if ($validationExitCode -eq 0) { 'PASS' } else { 'FAIL' }
$summary = @(
	"Unity version: $editorVersion",
	"Compilation and EditMode: $testStatus (exit $testExitCode; $testCount tests, $failedTestCount failed)",
	"GameData validation: $validationStatus (exit $validationExitCode)",
	"EditMode output: $testOutputPath",
	"GameData CLI output: $validationOutputPath",
	"GameData report: $validatorReportCopyPath"
)

[IO.File]::WriteAllLines($summaryPath, $summary)
$summary | ForEach-Object { Write-Output $_ }
Write-Output "Summary: $summaryPath"

if ($testExitCode -ne 0 -or $validationExitCode -ne 0) {
	exit 1
}