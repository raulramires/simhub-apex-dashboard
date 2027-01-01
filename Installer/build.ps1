param([string]$OutputPath=(Join-Path $PSScriptRoot '..\packages\Apex-Setup.exe'))
$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try {
  Add-Type -AssemblyName System.IO.Compression.FileSystem
  foreach($name in 'Apex DT8','Apex Waykron 7','Apex Rally DT8','Apex Rally Waykron 7','Apex Oval DT8','Apex Oval Waykron 7'){
    $zip=[IO.Compression.ZipFile]::OpenRead((Resolve-Path "..\packages\$name.simhubdash"))
    try {
      $reader=[IO.StreamReader]::new($zip.GetEntry("$name/$name.djson").Open())
      try {$settings=($reader.ReadToEnd()|ConvertFrom-Json).SettingsBuilder.Settings}finally{$reader.Dispose()}
      $defaults=@{DriverName='DRIVER NAME';DriverNumber='00';DriverFlag='checkered'}
      foreach($key in $defaults.Keys){
        if(($settings|Where-Object PropertyName -eq $key).DefaultValue -cne $defaults[$key]){throw "Expected public defaults in $name"}
      }
    } finally {$zip.Dispose()}
  }
  $sim='C:\Program Files (x86)\SimHub'
  $csc="$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
  $temp=New-Item -ItemType Directory -Path (Join-Path $env:TEMP ([guid]::NewGuid().ToString()))
  $dll=Join-Path $temp.FullName "ApexFuel.Plugin.dll"
  & ..\Apex-Fuel\compile.ps1 -OutputPath $dll
  if($LASTEXITCODE){throw 'Fuel build failed'}
  $version=[Reflection.AssemblyName]::GetAssemblyName($dll).Version
  $stamp=Join-Path $temp.FullName 'Version.cs'
  ('[assembly:System.Reflection.AssemblyVersion("'+$version+'")]')|Set-Content -LiteralPath $stamp -Encoding ASCII
  & $csc /nologo /r:System.Web.Extensions.dll /optimize+ /target:winexe "/out:$OutputPath" /r:System.IO.Compression.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll "/resource:..\packages\Apex DT8.simhubdash,DT8" "/resource:..\packages\Apex Waykron 7.simhubdash,Waykron" "/resource:..\packages\Apex Rally DT8.simhubdash,RallyDT8" "/resource:..\packages\Apex Rally Waykron 7.simhubdash,RallyWaykron" "/resource:..\packages\Apex Oval DT8.simhubdash,OvalDT8" "/resource:..\packages\Apex Oval Waykron 7.simhubdash,OvalWaykron" "/resource:$dll,Fuel" /resource:..\Fonts\ApexDisplay-Bold.ttf,Font /resource:OFL.txt,OFL.txt /resource:..\FLAG-LICENSE.txt,FLAG-LICENSE.txt /resource:..\LICENSE,LICENSE Setup.cs Update.cs UpdateForm.cs $stamp
  if($LASTEXITCODE){throw 'Installer build failed'}
} finally {Pop-Location}
