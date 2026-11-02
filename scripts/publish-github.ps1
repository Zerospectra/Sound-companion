param([string]$RepositoryName='Sound-companion')
$ErrorActionPreference='Stop'
Set-Location (Split-Path -Parent $PSScriptRoot)
if($RepositoryName -notmatch '^[A-Za-z0-9_.-]+$'){throw 'Invalid GitHub repository name'}
git rev-parse --verify HEAD | Out-Null
if($LASTEXITCODE -ne 0){throw 'The local Git repository must have a commit before publishing'}
if((git status --porcelain)){throw 'Commit or preserve local changes before publishing'}

# Use the normal Git credential helper in this user's Windows session. Never print
# or persist its credential response. Tokens are sent only to api.github.com;
# git push subsequently uses the installed Git credential helper itself.
$credentialText=$null
$credentialMap=@{}
$headers=@{}
try{
 $start=[Diagnostics.ProcessStartInfo]::new()
 $start.FileName=(Get-Command git).Source
 $start.Arguments='credential fill'
 $start.UseShellExecute=$false;$start.RedirectStandardInput=$true
 $start.RedirectStandardOutput=$true;$start.RedirectStandardError=$true
 $start.EnvironmentVariables['GIT_TERMINAL_PROMPT']='0';$start.EnvironmentVariables['GCM_INTERACTIVE']='never'
 $process=[Diagnostics.Process]::Start($start)
 $process.StandardInput.WriteLine('protocol=https')
 $process.StandardInput.WriteLine('host=github.com')
 $process.StandardInput.WriteLine('');$process.StandardInput.Close()
 $credentialText=$process.StandardOutput.ReadToEnd()
 $errorText=$process.StandardError.ReadToEnd();$process.WaitForExit()
 if($process.ExitCode -ne 0){throw 'GitHub credentials could not be read. Run this script in your normal Windows PowerShell session and sign in through Git Credential Manager if needed.'}
 foreach($line in ($credentialText -split "`n")){
  $pair=$line.TrimEnd("`r") -split '=',2
  if($pair.Count -eq 2){$credentialMap[$pair[0]]=$pair[1]}
 }
 if(!$credentialMap['password']){throw 'The Git credential helper returned no GitHub token'}
 $headers=@{Authorization='Bearer '+$credentialMap['password'];Accept='application/vnd.github+json';'X-GitHub-Api-Version'='2022-11-28';'User-Agent'='SoundCompanion-Publish'}
 $account=Invoke-RestMethod -Uri 'https://api.github.com/user' -Headers $headers
 $fullName=$account.login+'/'+$RepositoryName
 Write-Host ('Publishing under authenticated Windows GitHub account: '+$account.login)
 $repository=$null
 try{$repository=Invoke-RestMethod -Uri ('https://api.github.com/repos/'+$fullName) -Headers $headers}
 catch{if([int]$_.Exception.Response.StatusCode -ne 404){throw}}
 if(!$repository){
  $body=@{name=$RepositoryName;private=$true;description='Native Windows audio companion with system-wide EQ and device diagnostics';auto_init=$false} | ConvertTo-Json
  $repository=Invoke-RestMethod -Method Post -Uri 'https://api.github.com/user/repos' -Headers $headers -ContentType 'application/json' -Body $body
 }
 if($repository.owner.login -ne $account.login){throw 'Repository owner does not match the authenticated machine account'}
 $target='https://github.com/'+$fullName+'.git'
 $remotes=@(git remote)
 if($remotes -contains 'origin'){$origin=git remote get-url origin;if($origin -ne $target){throw 'An existing origin points elsewhere; no remote was changed'}}
 else{git remote add origin $target;if($LASTEXITCODE -ne 0){throw 'Could not add GitHub origin'}}
 git push --set-upstream origin main
 if($LASTEXITCODE -ne 0){throw 'Push failed. No force-push was attempted; inspect the existing repository and credentials.'}
 $publishedUrl=$repository.html_url
 Add-Content -LiteralPath MILESTONES.md -Value ("`n### GitHub publication complete`nPrivate repository: "+$publishedUrl+"`nPublished under the GitHub account returned by the machine's Git credential helper.")
 git add -- MILESTONES.md
 git commit -m 'Record GitHub publication milestone'
 if($LASTEXITCODE -ne 0){throw 'Could not record publication milestone'}
 git push
 if($LASTEXITCODE -ne 0){throw 'The main push succeeded, but the milestone follow-up commit could not be pushed'}
 New-Item -ItemType Directory -Path work -Force | Out-Null
 @{url=$publishedUrl;account=$account.login;commit=(git rev-parse HEAD)} | ConvertTo-Json | Set-Content work/github-publication.json
 Write-Host ('PUBLISHED: '+$publishedUrl)
}
finally{$credentialText=$null;$credentialMap.Clear();$headers.Clear()}
