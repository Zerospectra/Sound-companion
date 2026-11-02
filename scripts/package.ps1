$ErrorActionPreference='Stop'
Set-Location (Split-Path -Parent $PSScriptRoot)
$packageFolder='outputs/AudioCompanion-win-x64-0.2.0'
if(!(Test-Path "$packageFolder/AudioCompanion.exe")){throw 'Run scripts/build.ps1 first'}
$sourceStage=Join-Path $PWD ('work/source-package-'+[Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $sourceStage -Force | Out-Null
$sourceFiles=@(rg --files src tests scripts docs -g '!**/bin/**' -g '!**/obj/**')
$sourceFiles+=@('AudioCompanion.slnx','Directory.Build.props','NuGet.Config','README.md','AGENTS.md','CLAUDE.md','THIRD-PARTY-NOTICES.md','MILESTONES.md','.gitignore')
foreach($sourceFile in $sourceFiles){
 $sourceTarget=Join-Path $sourceStage $sourceFile
 New-Item -ItemType Directory -Path (Split-Path -Parent $sourceTarget) -Force | Out-Null
 Copy-Item -LiteralPath $sourceFile -Destination $sourceTarget
}
Compress-Archive -LiteralPath $packageFolder -DestinationPath outputs/AudioCompanion-win-x64-0.2.0.zip -Force
Compress-Archive -Path "$sourceStage/*" -DestinationPath outputs/AudioCompanion-source.zip -Force
node scripts/verify-package.mjs
if($LASTEXITCODE -ne 0){throw 'Package verification failed'}
