param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Debug'
)

$ErrorActionPreference = 'Stop'
$repositoryDirectory = Split-Path -Parent $PSScriptRoot
$visualStudioLocator = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio/Installer/vswhere.exe'
if (-not (Test-Path -LiteralPath $visualStudioLocator)) {
    throw 'Visual Studio Installer/vswhere.exe is required to locate MSBuild and VSTest.'
}
$installationDirectory = & $visualStudioLocator -latest -products * -requires Microsoft.Component.MSBuild `
    -property installationPath
$buildExecutable = Join-Path $installationDirectory 'MSBuild/Current/Bin/MSBuild.exe'
$testExecutable = Join-Path $installationDirectory `
    'Common7/IDE/CommonExtensions/Microsoft/TestWindow/vstest.console.exe'
$runDirectory = Join-Path ([IO.Path]::GetTempPath()) ('MisionesBazas-Tests-' + [Guid]::NewGuid().ToString('N'))
$buildDirectory = Join-Path $runDirectory 'bin'
$resultDirectory = Join-Path $runDirectory 'results'
& $buildExecutable (Join-Path $repositoryDirectory 'TrickTakingMissions.slnx') /restore /t:Build /v:q /nologo `
    /m:1 /nodeReuse:false /p:UseSharedCompilation=false /p:NuGetAudit=false `
    "/p:Configuration=$Configuration" "/p:OutDir=$buildDirectory/" /p:CopyRetryCount=0
if ($LASTEXITCODE -ne 0) {
    throw 'Build failed. Tests were not executed.'
}
$testAssemblies = @(Get-ChildItem -LiteralPath $buildDirectory -Filter '*.Tests.dll' | ForEach-Object FullName)
if ($testAssemblies.Count -eq 0) {
    throw 'No test assemblies were found.'
}
& $testExecutable $testAssemblies /logger:trx "/ResultsDirectory:$resultDirectory"
$testExitCode = $LASTEXITCODE
Write-Host "Test evidence: $resultDirectory"
exit $testExitCode
