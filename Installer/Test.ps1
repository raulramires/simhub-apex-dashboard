param([string]$SetupPath=(Join-Path $PSScriptRoot '..\packages\Apex-Setup.exe'))
$ErrorActionPreference='Stop'
& "$PSScriptRoot\TestScreens.ps1"
Push-Location $PSScriptRoot
try {
  $exe=[Reflection.Assembly]::Load([IO.File]::ReadAllBytes((Resolve-Path $SetupPath)))
  $install=$exe.GetType("Setup").GetMethod("Install",[Reflection.BindingFlags]"Static,NonPublic")
  $p=(New-Item -ItemType Directory -Path (Join-Path $env:TEMP ("ApexTest-"+[guid]::NewGuid()))).FullName
  # Use callbacks in a disposable directory. Never register a test font with Windows.
  $font=$exe.GetType('Setup').GetMethod('EnsureFont',[Reflection.BindingFlags]'Static,NonPublic')
  $state=@{File='';Calls=0}
  $get=[Func[string]]{$state.File}
  $put=[Action[string]]{param($file) $state.File=$file;$state.Calls++}
  $fontDir="$p\TestFonts"
  $font.Invoke($null,@($fontDir,$get,$put))
  $font.Invoke($null,@($fontDir,$get,$put))
  $expected=(Get-FileHash "$PSScriptRoot\..\Fonts\ApexDisplay-Bold.ttf").Hash
  if($state.Calls -ne 1 -or (Get-FileHash $state.File).Hash -ne $expected){throw 'Font payload or repeated registration'}
  Set-Content -LiteralPath $state.File 'damaged'
  $font.Invoke($null,@($fontDir,$get,$put))
  if($state.Calls -ne 2 -or (Get-FileHash $state.File).Hash -ne $expected){throw 'Font repair failed'}
  'Font payload, idempotency and repair passed'
  $failed=$false
  try {$install.Invoke($null,@($p,$true,$true,$true,$true,$true,$true,$true))}catch{$failed=$true}
  if(!$failed){throw "Invalid directory accepted"}
  foreach($file in "SimHubWPF.exe","SimHub.Plugins.dll","ApexFuel.Plugin.dll"){Set-Content (Join-Path $p $file) 'old'}
  $backup=$install.Invoke($null,@($p,$true,$false,$false,$false,$false,$false,$false))
  if((Test-Path "$p\DashTemplates\Apex Rally*") -or (Test-Path "$p\DashTemplates\Apex Waykron 7") -or (Get-Content "$p\ApexFuel.Plugin.dll") -ne "old"){throw "Selection failed"}
  $dt="$p\DashTemplates\Apex DT8\Apex DT8.djson"
  Set-Content $dt "custom"
  New-Item -ItemType Directory -Path "$p\DashTemplates\Apex Waykron 7\Apex Waykron 7.djson" -Force |Out-Null
  $failed=$false
  try{$install.Invoke($null,@($p,$true,$true,$true,$true,$true,$true,$true))}catch{$failed=$true; $_.Exception.GetBaseException().Message}
  if(!$failed -or (Get-Content $dt) -ne "custom"){throw "Rollback failed"}
  Rename-Item -LiteralPath "$p\DashTemplates\Apex Waykron 7\Apex Waykron 7.djson" -NewName "test-conflict"
  $backup=$install.Invoke($null,@($p,$true,$true,$true,$true,$true,$true,$true))
  if((Get-Content "$backup\DashTemplates\Apex DT8\Apex DT8.djson") -ne "custom" -or (Get-Content "$backup\ApexFuel.Plugin.dll") -ne 'old'){throw 'Backup failed'}
  foreach($name in 'Apex DT8','Apex Waykron 7','Apex Rally DT8','Apex Rally Waykron 7','Apex Oval DT8','Apex Oval Waykron 7'){
    foreach($f in Get-ChildItem "..\$name" -File){
      if((Get-FileHash $f.FullName).Hash -ne (Get-FileHash "$p\DashTemplates\$name\$($f.Name)").Hash){throw "Payload mismatch"}
    }
  }
  [Reflection.AssemblyName]::GetAssemblyName("$p\ApexFuel.Plugin.dll").Name
  "Installer verified in $p"
} finally {Pop-Location}
