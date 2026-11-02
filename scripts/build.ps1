param([switch]$SkipPublish,[string]$OutputDirectory='outputs/AudioCompanion-win-x64-0.2.0')
$ErrorActionPreference='Stop'
Set-Location (Split-Path -Parent $PSScriptRoot)
$env:DOTNET_CLI_HOME=Join-Path $PWD 'work/dotnet'
$env:DOTNET_CLI_TELEMETRY_OPTOUT='1'
$env:DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE='true'
$env:MSBuildEnableWorkloadResolver='false'
$env:NUGET_HTTP_CACHE_PATH=Join-Path $PWD 'work/nuget-http'
$env:NUGET_SCRATCH=Join-Path $PWD 'work/nuget-scratch'
dotnet restore AudioCompanion.slnx --packages work/nuget --disable-parallel -m:1 -nr:false
if($LASTEXITCODE -ne 0){throw 'Restore failed'}
dotnet build AudioCompanion.slnx -c Release --no-restore -m:1 -nr:false -p:UseSharedCompilation=false -warnaserror
if($LASTEXITCODE -ne 0){throw 'Build failed'}
& 'tests/AudioCompanion.Tests/bin/Release/net10.0/AudioCompanion.Tests.exe'
if($LASTEXITCODE -ne 0){throw 'Regression checks failed'}
if(!$SkipPublish){
 dotnet publish src/AudioCompanion.Windows/AudioCompanion.Windows.csproj -c Release --no-restore --self-contained false -o $OutputDirectory -m:1 -nr:false -p:UseSharedCompilation=false
 if($LASTEXITCODE -ne 0){throw 'Publish failed; exit any running package before rebuilding'}
 Copy-Item docs/SETUP.md,docs/CAPTURE-GUIDE.md,docs/KNOWN-CAPABILITIES.md,THIRD-PARTY-NOTICES.md $OutputDirectory -Force
 Copy-Item docs/licenses $OutputDirectory -Recurse -Force
}
