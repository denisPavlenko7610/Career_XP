param(
	[Parameter(Mandatory = $true)]
	[ValidateSet('EditMode', 'PlayMode', 'Build')]
	[string]$Task,

	[ValidateSet('StandaloneWindows64', 'Android', 'WebGL')]
	[string]$Target = 'StandaloneWindows64',

	[string]$Output,

	[switch]$AllowDirty
)

$project = Split-Path -Parent $PSScriptRoot
$stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
$logs = Join-Path $project 'Logs'
$results = Join-Path $project 'TestResults'

New-Item -ItemType Directory -Force -Path $logs, $results | Out-Null

if ($Task -eq 'Build') {
	if (-not $Output) {
		$Output = switch ($Target) {
			'StandaloneWindows64' { Join-Path $project 'Builds/Windows/CareerXP.exe' }
			'Android' { Join-Path $project 'Builds/Android/CareerXP.apk' }
			'WebGL' { Join-Path $project 'Builds/Web' }
		}
	}

	$log = Join-Path $logs "build-$Target-$stamp.log"
	$arguments = @('build', $project, '--target', $Target, '--execute-method', 'CareerXP.Editor.Build.BuildCommand.Build', '--output', $Output, '--log-file', $log)

	if ($AllowDirty) {
		$arguments += '--allow-dirty-build'
	}
}
else {
	$log = Join-Path $logs "test-$Task-$stamp.log"
	$report = Join-Path $results "$($Task.ToLower()).xml"
	$arguments = @('test', $project, '--mode', $Task, '--output', $report)
}

$console = Join-Path $logs "console-$Task-$stamp.log"

& unity @arguments 2>&1 | ForEach-Object { $line = "$_"; Write-Host $line; $line } | Out-File -Encoding utf8 -FilePath $console

$code = $LASTEXITCODE

if ($code -ne 0) {
	[Console]::Error.WriteLine("Unity $Task failed with exit code $code. Logs: $log, $console")
}

exit $code
