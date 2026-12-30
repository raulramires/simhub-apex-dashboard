param([switch]$TestUpdates)
$ErrorActionPreference='Stop'
$testFolder=New-Item -ItemType Directory -Path (Join-Path $env:TEMP ([guid]::NewGuid().ToString()))
. "$PSScriptRoot\compile.ps1" -OutputPath "$testFolder\ApexFuel.Plugin.dll"
& $csc /nologo /optimize+ /target:exe "/out:$testFolder\TestProfile.exe" @refs "/resource:$temp\themes.json,Themes" "/resource:$temp\flags.json,Flags" "$PSScriptRoot\ApexFuel.cs" "$PSScriptRoot\Profile.cs" "$PSScriptRoot\Rally.cs" "$PSScriptRoot\Results.cs" "$PSScriptRoot\Updates.cs" "/resource:$PSScriptRoot\..\Updates\publisher.xml,ApexPublisher" "$PSScriptRoot\TestProfile.cs"
if($LASTEXITCODE){throw "Profile test build failed"}
$prior=$env:APEX_TEST_CATALOG
try{
 if($TestUpdates){$env:APEX_TEST_CATALOG=(Resolve-Path "$PSScriptRoot\..").Path}
 & "$testFolder\TestProfile.exe"
}finally{$env:APEX_TEST_CATALOG=$prior}
if($LASTEXITCODE){throw "Profile tests failed"}
