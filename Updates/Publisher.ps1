# Run under the publisher's Windows account. Only the public key belongs in Git.
$ErrorActionPreference='Stop'
$keyFile=Join-Path $env:LOCALAPPDATA 'ApexDashboard\Signing\publisher.dpapi'
$pub=Join-Path $PSScriptRoot 'publisher.xml'
$key=[Security.Cryptography.RSA]::Create()
if(Test-Path -LiteralPath $keyFile){
 $private=[Security.Cryptography.ProtectedData]::Unprotect([IO.File]::ReadAllBytes($keyFile),$null,'CurrentUser')
 try{$key.FromXmlString([Text.Encoding]::UTF8.GetString($private))}finally{[Array]::Clear($private,0,$private.Length)}
}else{
 if(Test-Path -LiteralPath $pub){throw 'Signing key missing. Restore the publisher key using its original Windows account.'}
 $key.KeySize=3072
 [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($keyFile))
 $private=[Text.Encoding]::UTF8.GetBytes($key.ToXmlString($true))
 try{$encrypted=[Security.Cryptography.ProtectedData]::Protect($private,$null,'CurrentUser')}finally{[Array]::Clear($private,0,$private.Length)}
 $file=[IO.File]::Open($keyFile,'CreateNew','Write')
 try{$file.Write($encrypted,0,$encrypted.Length)}finally{$file.Dispose()}
}
if(!(Test-Path -LiteralPath $pub)){[IO.File]::WriteAllText($pub,$key.ToXmlString($false))}
if([IO.File]::ReadAllText($pub).Trim() -cne $key.ToXmlString($false)){throw 'Publisher key mismatch'}
