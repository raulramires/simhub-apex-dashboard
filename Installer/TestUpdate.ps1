# Run with Windows PowerShell 5.1 to match Setup's .NET Framework runtime.
param([string]$SetupPath="$PSScriptRoot\..\packages\Apex-Setup.exe")
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Web.Extensions
$t=(New-Item -ItemType Directory -Path (Join-Path $env:TEMP ("ApexUpdate-"+[guid]::NewGuid()))).FullName
$asm=[Reflection.Assembly]::Load([IO.File]::ReadAllBytes((Resolve-Path $SetupPath)))
$install=$asm.GetType('Setup').GetMethod('Install',[Reflection.BindingFlags]'Static,NonPublic')
$update=$asm.GetType('Setup').GetMethod('InstallCore',[Reflection.BindingFlags]'Static,NonPublic')
foreach($file in 'SimHubWPF.exe','SimHub.Plugins.dll'){Set-Content "$t\$file" 'fake'}
$null=$install.Invoke($null,@($t,$true,$false,$true,$false,$true,$true,$true))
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
$root="$t\ApexBackups"
$seeds=4..1|ForEach-Object {"$root\2020010$_-120000-000-abc123"}
$custom="$root\20181230-102000-000-abc123"
foreach($folder in ($seeds+@("$root\Manual",$custom))){
 $null=New-Item -ItemType Directory -Path $folder
 Set-Content "$folder\ApexFuel.Plugin.dll" 'fixture'
}
Set-Content "$custom\notes.txt" 'preserve'
$backup=$update.Invoke($null,@($t,$true,$false,$false,$false,$false,$false,$false,$true,$null))
foreach($i in 0..3){
 if((Test-Path -LiteralPath $seeds[$i]) -ne ($i -lt 2)){throw 'Incorrect retention order'}
}
$expected=@($backup,$custom,"$root\Manual")
$next=Get-Content "$t\$path" -Raw -Encoding UTF8|ConvertFrom-Json
if($next.Id -ne $id -or $next.SettingsBuilder.Settings[1].DefaultValue -ne 'Custom Driver' -or $next.Metadata.DashboardVersion -eq '0.1.0'){throw 'Identity or settings lost'}
if((Get-FileHash "$backup\$path").Hash -ne $hash -or (Get-FileHash "$t\$rally").Hash -ne $before){throw 'Backup or selection failed'}
foreach($index in 6,7){
 $name=if($index -eq 6){'Apex Oval DT8'}else{'Apex Oval Waykron 7'}
 $file="DashTemplates\$name\$name.djson"
 $d=Get-Content "$t\$file" -Raw -Encoding UTF8|ConvertFrom-Json
 $expectedVersion=$d.Metadata.DashboardVersion
 $d.Metadata.DashboardVersion=if($index -eq 6){'1.1.2'}else{'1.1.3'}
 $d.Id=$id
 $d.SettingsBuilder.Settings[1].DefaultValue='Oval Driver'
 $d|ConvertTo-Json -Depth 100 -Compress|Set-Content "$t\$file" -Encoding UTF8
 $oldHash=(Get-FileHash "$t\$file").Hash
 $opts=@($t,$false,$false,$false,$false,$false,$false,$false,$true,$null)
 $opts[$index]=$true
 $saved=$update.Invoke($null,$opts)
 $expected+=$saved
 $after=Get-Content "$t\$file" -Raw -Encoding UTF8|ConvertFrom-Json
 if($after.Id -ne $id -or $after.Metadata.DashboardVersion -ne $expectedVersion -or $after.SettingsBuilder.Settings[1].DefaultValue -ne 'Oval Driver' -or (Get-FileHash "$saved\$file").Hash -ne $oldHash){throw "Update failed for $name"}
}
foreach($index in 1,2,5,6,7){
 $opts=@($t,$false,$false,$false,$false,$false,$false,$false,$true,$null)
 $opts[$index]=$true
 $failed=$false
 try{$null=$update.Invoke($null,$opts)}catch{$failed=$_.Exception.GetBaseException() -is [IO.IOException]}
 if(!$failed){throw "Unexpected result for component $index"}
}
"Update retained dashboard ID, defaults, unselected files and backup. Missing and current components rejected."

$actual=@(Get-ChildItem -LiteralPath $root -Directory | ForEach-Object FullName)
if(Compare-Object $expected $actual){throw 'Incorrect retained backups across components'}
if((Get-Content "$custom\notes.txt") -ne 'preserve'){throw 'Unrelated data modified'}

# Force a write conflict in the disposable installation after backup creation.
$next.Metadata.DashboardVersion='0.1.0'
$next|ConvertTo-Json -Depth 100 -Compress|Set-Content "$t\$path" -Encoding UTF8
$hash=(Get-FileHash "$t\$path").Hash
$fontFailure=[Action]{throw 'Simulated font registration failure'}
$failed=$false
try{$null=$update.Invoke($null,@($t,$true,$false,$false,$false,$false,$false,$false,$true,$fontFailure))}
catch{$failed=$_.Exception.GetBaseException().Message -like '*Simulated font registration failure*Changes rolled back.*'}
if(!$failed -or (Get-FileHash "$t\$path").Hash -ne $hash){throw 'Failed font installation did not restore the dashboard'}
'Font failure rolled back selected dashboard files.'
Rename-Item -LiteralPath "$t\$path.png" -NewName 'saved.png'
$null=New-Item -ItemType Directory -Path "$t\$path.png"
$rolledBack=$false
try{$null=$update.Invoke($null,@($t,$true,$false,$false,$false,$false,$false,$false,$true,$null))}
catch{$rolledBack=$_.Exception.GetBaseException().Message -like '*Changes rolled back.*'}
if(!$rolledBack -or (Get-FileHash "$t\$path").Hash -ne $hash){throw 'Rollback failed'}
$remaining=@(Get-ChildItem -LiteralPath $root -Directory | ForEach-Object FullName)
if($remaining.Count -ne $expected.Count+2 -or @($expected|Where-Object {$_ -notin $remaining}).Count){throw 'Failed update pruned backups'}
'Verified three-backup retention across updates, custom folder protection and rollback without pruning.'
