$ErrorActionPreference='Stop'
$dir=New-Item -ItemType Directory -Path (Join-Path $env:TEMP ("ApexFlow-"+[guid]::NewGuid()))
Push-Location $PSScriptRoot
try{
 & "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:exe /main:TestFlow "/out:$dir\TestFlow.exe" /r:System.Web.Extensions.dll /r:System.IO.Compression.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll Setup.cs Update.cs UpdateForm.cs TestFlow.cs
 if($LASTEXITCODE){throw 'Test build failed'}
 & "$dir\TestFlow.exe"
 if($LASTEXITCODE){throw 'Update flow tests failed'}
}finally{Pop-Location}
