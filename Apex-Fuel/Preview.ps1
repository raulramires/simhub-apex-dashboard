# Compile only the static sample geometry, palette slots and flag images used by the settings UI.
function Get-PreviewColor($item,$property) {
 $slots='Base Panel Header Strip Label HeaderValue Value Gear FuelLevel HeaderLabel'.Split(' ')
 $expr=$item.Bindings.$property.Formula.Expression
 if ($property -eq 'TextColor' -and $item.Name -in 'Last lap time','Predicted time') { $expr='' }
 foreach($m in [regex]::Matches([string]$expr,'variable\.Apex([A-Za-z]+)')){
  $index=$slots.IndexOf($m.Groups[1].Value)
  if($index -ge 0){return [string]$index}
 }
 if ($item.$property -like '#FF*'){return $item.$property}
 return 'Transparent'
}
function Get-PreviewItems($items){
 foreach($i in $items){
  if($null -ne $i.Childrens){Get-PreviewItems $i.Childrens;continue}
  if($i.Name -in 'Lap count compact','Lap count extended','Flag alert'){continue}
  @{X=$i.Left;Y=$i.Top;W=$i.Width;H=$i.Height;Text=[string]$i.Text;Size=[double]$i.FontSize;Left=($i.HorizontalAlignment -eq 0);Right=($i.HorizontalAlignment -eq 2);Inline=($i.Top -eq 338 -and $i.Height -eq 62)
    Ink=Get-PreviewColor $i 'TextColor';Fill=Get-PreviewColor $i 'BackgroundColor'}
 }
}
$expression=($dt.Variables.DashboardVariables|Where-Object VariableName -eq ApexPalette).ValueExpression.Expression
$colors=@{}
foreach($m in [regex]::Matches($expression,"(?:case '(\w+)':)?root.colors='([^']+)'")){
 $key=$m.Groups[1].Value
 if(!$key){$key='original'}
 $colors[$key]=@([regex]::Matches($m.Groups[2].Value,'#FF[0-9A-F]{6}').Value)
}
foreach($option in $choices[0].Options){if($colors[$option.Key].Count -ne 10){throw "Invalid palette $($option.Key)"}}
$way=Get-Content "$PSScriptRoot\..\Apex Waykron 7\Apex Waykron 7.djson" -Raw -Encoding UTF8|ConvertFrom-Json
function Get-RallyBands($name){
 $doc=Get-Content "$PSScriptRoot\..\$name\$name.djson" -Raw -Encoding UTF8 | ConvertFrom-Json
 foreach($layer in $doc.Screens[1].Items[0..5]){
  $bands=foreach($band in $layer.Childrens){
   if($band.Name -notmatch '^RPM (\d+)%'){throw "Missing RPM step in $name"}
   @{X=$band.Left;Y=$band.Top;W=$band.Width;H=$band.Height;Step=([int]$Matches[1]-75)/5}
  }
  ,@($bands)
 }
}
@{RallyDT=@(Get-RallyBands 'Apex Rally DT8');RallyWay=@(Get-RallyBands 'Apex Rally Waykron 7');Colors=$colors;DT=@(Get-PreviewItems $dt.Screens[1].Items[1..5]);Way=@(Get-PreviewItems $way.Screens[1].Items[1..5])} |
 ConvertTo-Json -Depth 6 -Compress | Set-Content "$temp\preview.json" -Encoding UTF8
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip=[IO.Compression.ZipFile]::OpenRead("$PSScriptRoot\..\Apex DT8\Apex DT8.djson.ressources")
try{
 foreach($theme in $choices[0].Options){
  foreach($device in 'DT8','Way'){
   $sample=$device+'_'+$theme.Key
   $file=Join-Path $PSScriptRoot "OvalPreviews\$sample.png"
   if(!(Test-Path -LiteralPath $file)){throw "Missing $sample. Run python Oval/preview.py."}
   '/resource:"'+$file+'",Oval_'+$sample
  }
 }
 foreach($flag in $choices[3].Options){
  $key=$flag.Key
  if($key -notmatch '^[a-z0-9_-]+$'){throw 'Invalid flag key'}
  [IO.Compression.ZipFileExtensions]::ExtractToFile($zip.GetEntry("Flag_$key.png"),"$temp\$key.png")
  '/resource:"'+$temp+'\'+$key+'.png",Flag_'+$key
 }
}finally{$zip.Dispose()}
