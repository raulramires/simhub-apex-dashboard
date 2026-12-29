$sim='C:\Program Files (x86)\SimHub'
$csc="$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$refs=@("/r:$sim\SimHub.Plugins.dll","/r:$sim\GameReaderCommon.dll","/r:$sim\Newtonsoft.Json.dll","/r:$sim\SimHub.Logging.dll")
& $csc /nologo /optimize+ /target:library /out:ApexFuel.Plugin.dll @refs ApexFuel.cs
