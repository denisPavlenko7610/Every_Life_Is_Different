param([string] $Project = (Split-Path -Parent $PSScriptRoot))

$ErrorActionPreference = 'Stop'
$CloneDirectoryName = '.modules'
$Modules = @(
	@{ Name = 'UnityTemplates'; Linker = 'Tools\Link-UnityTemplates.ps1'; Mount = 'Assets\UnityTemplates' },
	@{ Name = 'RD.DependencyInjection'; Linker = 'Tools\Link-DependencyInjection.ps1'; Mount = 'Assets\RD' }
)

$projectRoot = (Resolve-Path -LiteralPath $Project).Path
$sharedRoot = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$cloneRoot = Join-Path $projectRoot $CloneDirectoryName
$lockPath = Join-Path $projectRoot 'Temp\UnityLockfile'

function Invoke-Git {
	param([string[]] $Arguments)

	& git @Arguments

	if ($LASTEXITCODE -ne 0) { throw "git $($Arguments -join ' ') failed with exit code $LASTEXITCODE." }
}

function Remove-ForeignJunctions {
	param([string] $Directory, [string] $Clone)

	if (-not (Test-Path -LiteralPath $Directory)) { return }

	foreach ($child in Get-ChildItem -LiteralPath $Directory -Directory -Force) {
		if ($child.LinkType -ne 'Junction') { Remove-ForeignJunctions $child.FullName $Clone }
		elseif (-not "$($child.Target)".StartsWith("$Clone\", [StringComparison]::OrdinalIgnoreCase)) { [IO.Directory]::Delete($child.FullName) }
	}
}

if (Test-Path -LiteralPath $lockPath) {
	try { [IO.File]::Open($lockPath, 'Open', 'ReadWrite', 'None').Dispose() }
	catch { throw "Close the Unity Editor of '$projectRoot' first." }
}

foreach ($module in $Modules) {
	$shared = Join-Path $sharedRoot $module.Name
	$clone = Join-Path $cloneRoot $module.Name

	if (-not (Test-Path -LiteralPath (Join-Path $shared '.git'))) { throw "Shared checkout was not found: $shared" }

	if (Test-Path -LiteralPath $clone) {
		if (& git -C $clone status --porcelain --untracked-files=no) { throw "Private clone has local changes: $clone" }

		Invoke-Git @('-C', $clone, 'pull', '--quiet', '--ff-only')
	}
	else {
		[void] [IO.Directory]::CreateDirectory($cloneRoot)
		Invoke-Git @('clone', '--quiet', '--no-hardlinks', $shared, $clone)
	}

	if (& git -C $shared status --porcelain) { Write-Warning "$($module.Name): uncommitted changes of the shared checkout are not included." }

	Remove-ForeignJunctions (Join-Path $projectRoot $module.Mount) $clone
	& (Join-Path $clone $module.Linker) -Project $projectRoot
	Write-Output "$($module.Name): $(& git -C $clone log -1 --format='%h %s')"
}
