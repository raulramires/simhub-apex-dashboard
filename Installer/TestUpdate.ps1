# Run with Windows PowerShell 5.1 to match Setup's .NET Framework runtime.
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Web.Extensions
$t=(New-Item -ItemType Directory -Path (Join-Path $env:TEMP ("ApexUpdate-"+[guid]::NewGuid()))).FullName
$asm=[Reflection.Assembly]::Load([IO.File]::ReadAllBytes((Resolve-Path "$PSScriptRoot\..\packages\Apex-Setup.exe")))
$install=$asm.GetType('Setup').GetMethod('Install',[Reflection.BindingFlags]'Static,NonPublic')
$update=$asm.GetType('Setup').GetMethod('InstallCore',[Reflection.BindingFlags]'Static,NonPublic')
foreach($file in 'SimHubWPF.exe','SimHub.Plugins.dll'){Set-Content "$t\$file" 'fake'}
$null=$install.Invoke($null,@($t,$true,$false,$true,$false,$true))
$path='DashTemplates\Apex DT8\Apex DT8.djson'
$rally='DashTemplates\Apex Rally DT8\Apex Rally DT8.djson'
$before=(Get-FileHash "$t\$rally").Hash
$d=Get-Content "$t\$path" -Raw -Encoding UTF8|ConvertFrom-Json
$id=[guid]::NewGuid().ToString()
$d.Id=$id
$d.Metadata.DashboardVersion='0.1.0'
$d.SettingsBuilder.Settings[1].DefaultValue='Custom Driver'
$d|ConvertTo-Json -Depth 100 -Compress|Set-Content "$t\$path" -Encoding UTF8
$hash=(Get-FileHash "$t\$path").Hash
$backup=$update.Invoke($null,@($t,$true,$false,$false,$false,$false,$true))
$next=Get-Content "$t\$path" -Raw -Encoding UTF8|ConvertFrom-Json
if($next.Id -ne $id -or $next.SettingsBuilder.Settings[1].DefaultValue -ne 'Custom Driver' -or $next.Metadata.DashboardVersion -eq '0.1.0'){throw 'Identity or settings lost'}
if((Get-FileHash "$backup\$path").Hash -ne $hash -or (Get-FileHash "$t\$rally").Hash -ne $before){throw 'Backup or selection failed'}
foreach($index in 1,2,5){
 $opts=@($t,$false,$false,$false,$false,$false,$true)
 $opts[$index]=$true
 $failed=$false
 try{$null=$update.Invoke($null,$opts)}catch{$failed=$_.Exception.GetBaseException() -is [IO.IOException]}
 if(!$failed){throw "Unexpected result for component $index"}
}
"Update retained dashboard ID, defaults, unselected files and backup. Missing and current components rejected."
