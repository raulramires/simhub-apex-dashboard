$ErrorActionPreference='Stop'
$sim='C:\Program Files (x86)\SimHub'
[void][Reflection.Assembly]::LoadFrom("$sim\Jint.dll")
[void][Reflection.Assembly]::LoadFrom("$sim\NCalc.dll")
foreach($name in 'Apex Rally DT8','Apex Rally Waykron 7'){
    $doc=Get-Content -LiteralPath "$PSScriptRoot\..\$name\$name.djson" -Raw | ConvertFrom-Json
    $items=$doc.Screens[1].Items
    $expr=($doc.Variables.DashboardVariables | Where-Object VariableName -eq RallyShift).ValueExpression.Expression
    $engine=[Jint.Engine]::new()
    foreach($case in @(
        @(6799,8000,'false','000'), @(6800,8000,'false','100'),
        @(7199,8000,'false','100'), @(7200,8000,'false','110'),
        @(8000,8000,'false','110'), @(8000,8000,'true','111'),
        @(7000,8000,'true','101'), @(8000,0,'false','000'),
        @('null','null','null','000'), @(0,0,'true','001')
    )){
        $rpm,$limit,$red,$expected=$case
        $js="(function(){var data={Rpms:$rpm,CarSettings_RedLineRPM:$limit,CarSettings_RPMRedLineReached:$red};function "+'$prop(k){return data[k];}'+$expr+'})()'
        $level=[double]$engine.Evaluate($js).ToString()
        for($i=0;$i -lt 3;$i++){
            $calc=[NCalc.Expression]::new($items[$i].Bindings.BackgroundColor.Formula.Expression,[NCalc.EvaluateOptions]::NoCache)
            $calc.Parameters['variable.RallyShift']=$level
            $color=if($expected[$i] -eq '1'){@('#FF228B22','#FFFFCA01','#FFCC0000')[$i]}else{'#FF000000'}
            if($calc.Evaluate() -ne $color){throw "$name RPM $case failed at $i"}
            if($items[$i+3].Font -ne 'Exo 2' -or $items[$i+3].FontWeight -ne 'Bold'){throw 'Font mismatch'}
        }
    }
    if([timespan]::FromMilliseconds(132239).ToString($items[3].Bindings.Text.FormatString) -ne '2:12.23'){throw 'Incorrect time'}
    "$name passed"
}
