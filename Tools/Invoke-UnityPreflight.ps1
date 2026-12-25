[CmdletBinding()]
param(
	[int] $TestTimeoutSeconds = 1200
)

$ErrorActionPreference = 'Stop'

$PollSeconds = 5
$PassStatus = 'PASS'
$FailStatus = 'FAIL'
$SkippedStatus = 'NOT RUN'

$projectRoot = Split-Path -Parent $PSScriptRoot
$projectVersionPath = Join-Path $projectRoot 'ProjectSettings\ProjectVersion.txt'
$versionMatch = [regex]::Match([IO.File]::ReadAllText($projectVersionPath), '(?m)^m_EditorVersion:\s*(\S+)')

if (-not $versionMatch.Success) {
	throw "Unity version was not found in '$projectVersionPath'."
}

$editorVersion = $versionMatch.Groups[1].Value
$unityPath = (Get-Command 'unity' -ErrorAction Stop).Source
$runDirectory = Join-Path $projectRoot ('Logs\Preflight\' + (Get-Date -Format 'yyyyMMdd-HHmmss-fff'))
New-Item -ItemType Directory -Path $runDirectory | Out-Null

$summaryPath = Join-Path $runDirectory 'summary.txt'
$validatorReportPath = Join-Path $projectRoot 'Library\LifeSim\GameDataValidation.txt'

[Console]::OutputEncoding = [Text.Encoding]::UTF8

function Invoke-Unity([string[]] $Arguments, [string] $LogName) {
	$ErrorActionPreference = 'Continue'
	$lines = @(& $unityPath @Arguments | ForEach-Object { [string] $_ })
	$exitCode = $LASTEXITCODE
	[IO.File]::WriteAllLines((Join-Path $runDirectory $LogName), [string[]] $lines)

	return [pscustomobject]@{ ExitCode = $exitCode; Text = $lines -join "`n" }
}

function New-StepResult([string] $Status, [string] $Details) {
	return [pscustomobject]@{ Status = $Status; Details = $Details }
}

function Invoke-Compilation {
	$recompile = Invoke-Unity @('recompile', '--project-path', $projectRoot, '--format', 'json') 'compilation.json'

	if ($recompile.ExitCode -ne 0) {
		return New-StepResult $FailStatus "recompile exit $($recompile.ExitCode)"
	}

	$console = Invoke-Unity @('command', '--project-path', $projectRoot, 'console', 'status', '--format', 'json', '--result-only') 'console.json'

	if ($console.ExitCode -ne 0 -or ($console.Text | ConvertFrom-Json).groundTruth.compilationFailed -ne $false) {
		return New-StepResult $FailStatus 'the Editor reports failed compilation'
	}

	return New-StepResult $PassStatus 'no compile errors'
}

function Invoke-GameDataValidation {
	$startedAt = [DateTime]::UtcNow
	$validation = Invoke-Unity @('command', '--project-path', $projectRoot, 'content', 'validate_gamedata') 'gamedata-output.txt'

	if (-not (Test-Path -LiteralPath $validatorReportPath) -or [IO.File]::GetLastWriteTimeUtc($validatorReportPath) -lt $startedAt) {
		return New-StepResult $FailStatus "exit $($validation.ExitCode); no fresh report"
	}

	Copy-Item -LiteralPath $validatorReportPath -Destination (Join-Path $runDirectory 'gamedata-validation.txt')

	if ($validation.ExitCode -ne 0) {
		return New-StepResult $FailStatus "exit $($validation.ExitCode)"
	}

	return New-StepResult $PassStatus ([IO.File]::ReadAllLines($validatorReportPath)[0])
}

function Invoke-Tests([string] $Mode) {
	$start = Invoke-Unity @('command', '--project-path', $projectRoot, 'test', 'run', '--mode', $Mode, '--async-tests', 'true', '--format', 'json') "$Mode-start.json"
	$idMatch = [regex]::Match($start.Text, '"id"\s*:\s*"([0-9a-f]+)"')

	if ($start.ExitCode -ne 0 -or -not $idMatch.Success) {
		return New-StepResult $FailStatus "the run did not start (exit $($start.ExitCode))"
	}

	$deadline = [DateTime]::UtcNow.AddSeconds($TestTimeoutSeconds)

	while ([DateTime]::UtcNow -lt $deadline) {
		Start-Sleep -Seconds $PollSeconds
		$poll = Invoke-Unity @('command', '--project-path', $projectRoot, 'test', 'status', '--id', $idMatch.Groups[1].Value, '--detail', 'failures', '--format', 'json') "$Mode-results.json"

		try {
			$run = $poll.Text | ConvertFrom-Json
		} catch {
			continue
		}

		if (-not $run.status -or $run.status -eq 'running') {
			continue
		}

		if ($run.status -ne 'completed') {
			return New-StepResult $FailStatus "run status '$($run.status)'"
		}

		$counts = "$($run.summary.passed)/$($run.summary.total) passed, $($run.summary.failed) failed, $($run.summary.skipped) skipped"

		if ($run.summary.total -eq 0 -or $run.summary.failed -gt 0) {
			$run.results | ForEach-Object { Write-Host "  FAILED $($_.fullName): $($_.message)" }

			return New-StepResult $FailStatus $counts
		}

		return New-StepResult $PassStatus $counts
	}

	return New-StepResult $FailStatus "no result within $TestTimeoutSeconds s"
}

$steps = [ordered]@{
	'Compilation' = { Invoke-Compilation }
	'GameData validation' = { Invoke-GameDataValidation }
	'EditMode' = { Invoke-Tests 'editor' }
	'PlayMode' = { Invoke-Tests 'playmode' }
}

$summary = @("Unity version: $editorVersion")
$failed = $false

foreach ($name in $steps.Keys) {
	if ($failed) {
		$result = New-StepResult $SkippedStatus 'an earlier step failed'
	} else {
		Write-Host "Running: $name"

		try {
			$result = & $steps[$name]
		} catch {
			$result = New-StepResult $FailStatus $_.Exception.Message
		}

		$failed = $result.Status -ne $PassStatus
	}

	$summary += "$name`: $($result.Status) ($($result.Details))"
}

$summary += "Result: $(if ($failed) { $FailStatus } else { $PassStatus })"
[IO.File]::WriteAllLines($summaryPath, [string[]] $summary)
$summary | ForEach-Object { Write-Output $_ }
Write-Output "Logs: $runDirectory"

if ($failed) {
	exit 1
}

exit 0
