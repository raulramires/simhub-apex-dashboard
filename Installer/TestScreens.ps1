param([string[]]$Packages)
$ErrorActionPreference='Stop'
if(!$Packages){$Packages=(Get-ChildItem "$PSScriptRoot\..\packages\*.simhubdash").FullName}
$sim='C:\Program Files (x86)\SimHub'
Add-Type -AssemblyName PresentationFramework
Add-Type -AssemblyName System.IO.Compression.FileSystem
$assembly=[Reflection.Assembly]::LoadFrom("$sim\SimHub.Plugins.dll")
$loader=$assembly.GetType('SimHub.Plugins.OutputPlugins.GraphicalDash.ScreenItemsSource',$true)
foreach($path in $Packages){
    $zip=[IO.Compression.ZipFile]::OpenRead((Resolve-Path $path).Path)
    try {
        $entry=$zip.Entries | Where-Object FullName -like '*.djson'
        $reader=[IO.StreamReader]::new($entry.Open())
        try {$doc=[Newtonsoft.Json.Linq.JObject]::Parse($reader.ReadToEnd())}finally{$reader.Dispose()}
        $strict=$doc.GetValue('UseStrictJSIsolation')
        if($null -eq $strict -or $strict.Type.ToString() -ne 'Boolean' -or $strict.ToString() -ne 'False'){
            throw "Expected shared JavaScript engine in $path"
        }
        if($doc['Screens'].Count -ne 2){throw "Expected two screens in $path"}
        foreach($screen in $doc['Screens']){
            $json=$screen['Items'].ToString([Newtonsoft.Json.Formatting]::None)
            $source=$loader.GetConstructors(52)[0].Invoke(@($json.psobject.BaseObject,$null))
            $items=$loader.GetMethod('CreateItems',52).Invoke($source,$null)
            if(!$items.Count -or $items.Count -ne $screen['Items'].Count){throw "Failed to load $path"}
            "$path - $($screen.GetValue('Name').ToString()) - $($items.Count) items"
        }
    } finally {$zip.Dispose()}
}
