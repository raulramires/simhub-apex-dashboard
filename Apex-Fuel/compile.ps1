param([string]$OutputPath=(Join-Path $PSScriptRoot 'ApexFuel.Plugin.dll'))
$ErrorActionPreference='Stop'
$sim='C:\Program Files (x86)\SimHub'
$csc="$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$wpf="$env:windir\Microsoft.NET\Framework64\v4.0.30319\WPF"
$refs=@("/r:System.Net.Http.dll","/r:$sim\CodemastersReader.dll","/r:$sim\SimHub.Plugins.dll","/r:$sim\GameReaderCommon.dll","/r:$sim\Newtonsoft.Json.dll","/r:$sim\SimHub.Logging.dll","/r:$wpf\WindowsBase.dll","/r:$wpf\PresentationCore.dll","/r:$wpf\PresentationFramework.dll","/r:System.Xaml.dll")
$temp=New-Item -ItemType Directory -Path (Join-Path $env:TEMP ([guid]::NewGuid().ToString()))
$dt=(Get-Content "$PSScriptRoot\..\Apex DT8\Apex DT8.djson" -Raw -Encoding UTF8|ConvertFrom-Json)
$choices=$dt.SettingsBuilder.Settings
. "$PSScriptRoot\Preview.ps1" | Set-Content "$temp\flags.rsp" -Encoding utf8
$choices[0].Options|ConvertTo-Json|Set-Content "$temp\themes.json" -Encoding UTF8
$choices[3].Options|ConvertTo-Json|Set-Content "$temp\flags.json" -Encoding UTF8
$pluginInputs=@("@$temp\flags.rsp",
  "/resource:$temp\preview.json,Preview",
  "/resource:$PSScriptRoot\..\Rally\Styles.json,RallyStyles",
  "/resource:$PSScriptRoot\Panel.xaml,Panel",
  "$PSScriptRoot\Panel.cs",
  "$PSScriptRoot\Preview.cs",
  "/resource:$temp\themes.json,Themes",
  "/resource:$temp\flags.json,Flags",
  "$PSScriptRoot\ApexFuel.cs",
  "$PSScriptRoot\Profile.cs",
  "$PSScriptRoot\Rally.cs",
  "$PSScriptRoot\Results.cs",
  "$PSScriptRoot\Updates.cs",
  "/resource:$PSScriptRoot\..\Updates\publisher.xml,ApexPublisher")
& $csc /nologo /optimize+ /target:library "/out:$OutputPath" @refs @pluginInputs
if($LASTEXITCODE){throw 'Plugin build failed'}
