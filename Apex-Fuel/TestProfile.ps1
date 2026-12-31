param([switch]$TestUpdates)
$ErrorActionPreference='Stop'
$testFolder=New-Item -ItemType Directory -Path (Join-Path $env:TEMP ([guid]::NewGuid().ToString()))
. "$PSScriptRoot\compile.ps1" -OutputPath "$testFolder\ApexFuel.Plugin.dll"
& $csc /nologo /optimize+ /target:exe "/out:$testFolder\TestProfile.exe" @refs @pluginInputs "$PSScriptRoot\TestProfile.cs"
if($LASTEXITCODE){throw "Profile test build failed"}
# Mirror the installed SimHubWPF runtime and its system TLS defaults.
'<configuration><startup><supportedRuntime version="v4.0" sku=".NETFramework,Version=v4.8" /></startup></configuration>'|Set-Content "$testFolder\TestProfile.exe.config" -Encoding ASCII
$prior=$env:APEX_TEST_CATALOG
try{
 if($TestUpdates){$env:APEX_TEST_CATALOG=(Resolve-Path "$PSScriptRoot\..").Path}
 & "$testFolder\TestProfile.exe"
}finally{$env:APEX_TEST_CATALOG=$prior}
if($LASTEXITCODE){throw "Profile tests failed"}
