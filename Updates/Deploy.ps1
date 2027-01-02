#requires -Version 7.3
[CmdletBinding(DefaultParameterSetName='Check')]
param(
    [Parameter(Mandatory,ParameterSetName='Publish')][switch]$Publish,
    [Parameter(Mandatory,ParameterSetName='Publish')][ValidateLength(1,1200)][string]$Notes,
    [Parameter(Mandatory,ParameterSetName='Verify')][switch]$VerifyLive
)
$ErrorActionPreference='Stop'
$PSNativeCommandUseErrorActionPreference=$true
$repo=(Resolve-Path "$PSScriptRoot\..").Path
$setup='packages/Apex-Setup.exe'
$feed='Updates/catalog.json'
$names='Apex DT8','Apex Waykron 7','Apex Rally DT8','Apex Rally Waykron 7','Apex Oval DT8','Apex Oval Waykron 7'
$prefixes='dt8','waykron7','rally-dt8','rally-waykron7','oval-dt8','oval-waykron7'

function Read-StableCatalog {
    $envelope=Get-Content $feed -Raw | ConvertFrom-Json
    $json=[Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($envelope.Payload))
    return ($json | ConvertFrom-Json).Stable
}
function Test-PublicRelease {
    $env:APEX_LIVE_FEED='1'
    for($attempt=1;$attempt -le 12;$attempt++){
        try {
            pwsh -NoProfile -File ./Apex-Fuel/TestProfile.ps1 -TestUpdates
            return
        } catch {
            if($attempt -eq 12){throw 'Public verification failed. Inspect the remote feed and retry -VerifyLive without rebuilding.'}
            Write-Warning 'Public feed or installer verification failed. Retrying in 30 seconds.'
            Start-Sleep -Seconds 30
        }
    }
}
function Test-DashboardPackage($name) {
    $zip=[IO.Compression.ZipFile]::OpenRead((Resolve-Path "packages/$name.simhubdash"))
    try {
        if($zip.Entries.Count -ne 6){throw "Unexpected package contents for $name"}
        foreach($suffix in '','.metadata','.ressources','.00.png','.01.png','.png'){
            $file="$name/$name.djson$suffix"
            $stream=$zip.GetEntry($file).Open()
            try {
                if((Get-FileHash -InputStream $stream).Hash -ne (Get-FileHash -LiteralPath $file).Hash){
                    throw "Repackage stale file $file"
                }
            } finally {$stream.Dispose()}
        }
    } finally {$zip.Dispose()}
    $v=(Get-Content "$name/$name.djson" -Raw|ConvertFrom-Json).Metadata.DashboardVersion
    if($v -ne (Get-Content "$name/$name.djson.metadata" -Raw|ConvertFrom-Json).DashboardVersion){
        throw "Version mismatch for $name"
    }
    return $v
}
function Assert-ReleaseState {
    if((git branch --show-current) -ne 'main' -or (git rev-parse HEAD) -ne $base -or
       (git write-tree) -ne $indexTree -or (git diff --name-only)){
        throw 'Use main with all tracked changes staged. Do not edit the release during testing.'
    }
    $urls=@(git remote get-url --push --all origin)
    if($urls.Count -ne 1 -or $urls[0] -notmatch '^(https://github\.com/|git@github\.com:)raulramires/simhub-apex-dashboard(\.git)?$'){
        throw 'Unexpected push destination.'
    }
    $remote=git ls-remote origin refs/heads/main
    if(($remote -split '\s+')[0] -ne $base){throw 'Local HEAD must match GitHub main before publishing.'}
}
$oldLive=$env:APEX_LIVE_FEED
Push-Location $repo
try {
    if($VerifyLive){Test-PublicRelease;return}
    $env:APEX_LIVE_FEED='0'
    if(!(Test-Path Updates/publisher.xml) -or !(Test-Path $feed)){throw 'Expected an existing signed release.'}
    $base=git rev-parse HEAD
    $changed=@(git diff --no-renames --name-only HEAD --)
    if($changed -contains $feed -or $changed -contains $setup -or $changed -contains 'Updates/publisher.xml'){
        throw 'Start with the committed installer, catalog and verification key.'
    }
    if($Publish){
        if(!$Notes.Trim() -or !$changed.Count){throw 'Stage a release and provide release notes.'}
        $indexTree=git write-tree
        Assert-ReleaseState
        git diff --cached --check
    }
    if($changed -match '(?i)(^|/)(ApexBackups|PluginsData|Replays|Signing)/|\.(dpapi|pfx|pem|key|telemetry\.json)$|(^|/)ApexFuel\.Plugin\.dll$'){
        throw 'Remove local data or signing material from the release selection.'
    }
    $work=Join-Path $env:TEMP ("ApexRelease-"+[guid]::NewGuid())
    [void](New-Item -ItemType Directory -Path $work)
    Write-Host "Candidate folder: $work"
    # Only tracked files and explicitly staged additions belong in a candidate.
    foreach($file in git -c core.quotepath=false ls-files){
        if(!(Test-Path -LiteralPath $file -PathType Leaf)){continue}
        $dest=Join-Path $work $file
        [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($dest))
        Copy-Item -LiteralPath $file -Destination $dest
    }
    Push-Location $work
    try {
        $stable=Read-StableCatalog
        $previous=@($stable.Versions[0..3]) + @($stable.OvalVersions) + @($stable.Versions[4])
        $plan=@()
        $tags=@()
        foreach($i in 0..5){
            $name=$names[$i]
            $version=Test-DashboardPackage $name
            $paths=@($changed|Where-Object {$_ -like "$name/*" -or $_ -eq "packages/$name.simhubdash"})
            if([version]$version -lt [version]$previous[$i] -or ($paths.Count -and [version]$version -eq [version]$previous[$i])){
                throw "Increase $name version above $($previous[$i])."
            }
            if([version]$version -gt [version]$previous[$i]){
                if(!$paths.Count){throw "No staged dashboard delta for $name."}
                $tag="$($prefixes[$i])-v$version"
                $plan+=@{Title="$name v$version";Paths=$paths;Tag=$tag}
                $tags+=$tag
                Write-Host "Dashboard: $name v$version"
            }
        }
        foreach($test in Get-ChildItem Apex-Fuel/test*.cjs){node $test.FullName}
        ./Oval/Test.ps1
        ./Rally/Test.ps1
        ./Apex-Fuel/TestProfile.ps1
        ./Installer/build.ps1
        ./Installer/Test.ps1
        powershell.exe -NoProfile -ExecutionPolicy Bypass -File Installer/TestUpdate.ps1
        ./Installer/TestFlow.ps1
        $v=[Reflection.AssemblyName]::GetAssemblyName((Resolve-Path $setup).Path).Version
        $pluginChanged=[version]$v.ToString(3) -gt [version]$previous[6]
        if([version]$v.ToString(3) -lt [version]$previous[6] -or
           (!$pluginChanged -and ($changed -match '^Apex-Fuel/(?![Tt]est).*\.(cs|xaml|png|ps1)$'))){
            throw 'Check plugin version and increment both assembly attributes for plugin changes.'
        }
        if($pluginChanged){$tags+="plugin-v$($v.ToString(3))"}
        Write-Host "Setup $v / tags: $tags"
        $hash=(Get-FileHash $setup).Hash
        if(!$Publish){Write-Host 'Checks passed. No signing, commits or uploads.';return}
        ./Updates/Sign.ps1 -Notes $Notes
        if((Read-StableCatalog).Sha256 -ne $hash){throw 'Signed checksum mismatch.'}
        ./Apex-Fuel/TestProfile.ps1 -TestUpdates
    } finally {Pop-Location}

    Assert-ReleaseState
    foreach($tag in $tags){
        if((git tag --list $tag) -or (git ls-remote origin "refs/tags/$tag")){throw "Tag exists: $tag"}
    }
    Copy-Item -LiteralPath (Join-Path $work $setup) -Destination $setup
    $catalog=[IO.File]::ReadAllText((Join-Path $work $feed))
    [IO.File]::WriteAllText((Join-Path $repo $feed),$catalog.Replace("$([char]13)$([char]10)","$([char]10)"))
    if((Get-FileHash $setup).Hash -ne $hash){throw 'Installer copy mismatch.'}
    git add -- $feed $setup
    git diff --cached --check
    $releaseTree=git write-tree
    foreach($item in $plan){
        $paths=$item.Paths
        git commit --only -m $item.Title -- @paths
        git tag $item.Tag
    }
    git commit -m "Publish Apex Setup $($v.ToString(3)) and signed update feed" -m $Notes
    if($pluginChanged){git tag "plugin-v$($v.ToString(3))"}
    if((git rev-parse 'HEAD^{tree}') -ne $releaseTree){throw 'Committed files changed unexpectedly. Inspect before pushing.'}
    $refs=@('refs/heads/main')+@($tags|ForEach-Object {"refs/tags/$_"})
    git push --atomic origin @refs
    $published=@(git ls-remote origin @refs)
    foreach($ref in $refs){
        if($published -notcontains "$(git rev-parse $ref)$([char]9)$ref"){throw "Verify remote $ref"}
    }
    Test-PublicRelease
} finally {
    $env:APEX_LIVE_FEED=$oldLive
    Pop-Location
}
