param([Parameter(Mandatory)][string]$Notes,[ValidateSet('Stable','Beta')][string]$Channel='Stable')
$ErrorActionPreference='Stop'
if($Notes.Length -gt 1200){throw 'Use release notes of at most 1200 characters.'}
. "$PSScriptRoot\Publisher.ps1"
try {
 $exePath=if($Channel -eq 'Beta'){"$PSScriptRoot\beta\Apex-Setup.exe"}else{"$PSScriptRoot\..\packages\Apex-Setup.exe"}
 $exe=[Reflection.Assembly]::Load([IO.File]::ReadAllBytes((Resolve-Path $exePath)))
 $versions=@()
 foreach($id in 'DT8','Waykron','RallyDT8','RallyWaykron','OvalDT8','OvalWaykron'){
  $zip=[IO.Compression.ZipArchive]::new($exe.GetManifestResourceStream($id))
  try {
   $entry=$zip.Entries|Where-Object FullName -like '*.djson'
   $reader=[IO.StreamReader]::new($entry.Open())
   try{$d=$reader.ReadToEnd()|ConvertFrom-Json}finally{$reader.Dispose()}
   $versions+=$d.Metadata.DashboardVersion
  }finally{$zip.Dispose()}
 }
 $buf=[IO.MemoryStream]::new()
 $exe.GetManifestResourceStream('Fuel').CopyTo($buf)
 $plugin=[Reflection.Assembly]::Load($buf.ToArray())
 if($plugin.GetName().Version -ne $exe.GetName().Version){throw 'Setup and plugin versions differ.'}
 $reader=[IO.StreamReader]::new($plugin.GetManifestResourceStream('ApexPublisher'))
 if($reader.ReadToEnd().Trim() -cne $key.ToXmlString($false)){throw 'This build has a different verification key.'}
 $oval=$versions[4..5]
 $versions=$versions[0..3]
 $versions+=$plugin.GetName().Version.ToString(3)
 $out=Join-Path $PSScriptRoot 'catalog.json'
 $catalog=[ordered]@{Stable=$null;Beta=$null}
 if(Test-Path $out){
  $old=Get-Content $out -Raw|ConvertFrom-Json
  $data=[Convert]::FromBase64String($old.Payload)
  if(!$key.VerifyData($data,[Convert]::FromBase64String($old.Signature),'SHA256',[Security.Cryptography.RSASignaturePadding]::Pkcs1)){throw 'Invalid previous catalog signature'}
  $previous=[Text.Encoding]::UTF8.GetString($data)|ConvertFrom-Json
  $catalog.Stable=$previous.Stable
  $catalog.Beta=$previous.Beta
 }
 if($Channel -eq 'Beta' -and !$catalog.Stable){throw 'Publish a stable build first.'}
 for($i=0;$i -lt 5;$i++){
  if($catalog.Stable -and [version]$versions[$i] -lt [version]$catalog.Stable.Versions[$i]){throw "Component $i is older than stable."}
 }
 if($catalog.Stable.OvalVersions){
  for($i=0;$i -lt 2;$i++){
   if([version]$oval[$i] -lt [version]$catalog.Stable.OvalVersions[$i]){throw "Oval component $i is older than stable."}
  }
 }
 $catalog[$Channel]=[ordered]@{Versions=$versions;OvalVersions=$oval;Sha256=(Get-FileHash $exePath).Hash;Notes=$Notes}
 if($Channel -eq 'Stable'){$catalog.Beta=$null}
 $bytes=[Text.Encoding]::UTF8.GetBytes(($catalog|ConvertTo-Json -Depth 6 -Compress))
 $sig=$key.SignData($bytes,'SHA256',[Security.Cryptography.RSASignaturePadding]::Pkcs1)
 $envelope=[ordered]@{Payload=[Convert]::ToBase64String($bytes);Signature=[Convert]::ToBase64String($sig)}
 [IO.File]::WriteAllText($out,($envelope|ConvertTo-Json)+[Environment]::NewLine)
 "Signed $Channel $versions Oval $oval"
}finally{$key.Dispose()}
