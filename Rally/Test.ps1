$ErrorActionPreference='Stop'
$sim='C:\Program Files (x86)\SimHub'
[void][Reflection.Assembly]::LoadFrom("$sim\Jint.dll")
[void][Reflection.Assembly]::LoadFrom("$sim\NCalc.dll")
foreach($name in 'Apex Rally DT8','Apex Rally Waykron 7'){
    $doc=Get-Content -LiteralPath "$PSScriptRoot\..\$name\$name.djson" -Raw | ConvertFrom-Json
    $items=$doc.Screens[1].Items
    $expr=($doc.Variables.DashboardVariables | Where-Object VariableName -eq RallyShift).ValueExpression.Expression
    $engine=[Jint.Engine]::new()
    $colors=@('#FF106031','#FF228B22','#FF35D059','#FFFFCA01','#FFFF8000','#FFCC0000')
    foreach($case in @(
        @(5999,8000,'false',0,0),@(6000,8000,'false',0,1),@(6400,8000,'false',0,2),
        @(6800,8000,'false',0,3),@(7200,8000,'false',0,4),@(7600,8000,'false',0,5),
        @(8000,8000,'false',0,6),@(7800,8000,'true',1,7),@(8000,0,'false',0,0),
        @('null','null','null',0,0),@(0,0,'true',0,6),@(8000,8000,'true',2,7,300),
        @(8000,8000,'true',2,0,600)
    )){
        $rpm,$limit,$red,$mode,$expected,$now=$case; if(!$now){$now=0}
        $js="(function(){var data={Rpms:$rpm,CarSettings_RedLineRPM:$limit,CarSettings_RPMRedLineReached:$red,'ApexFuel.RallyShiftMode':$mode};function "+'$prop(k){return data[k];}'+$expr.Replace('Date.now()',"$now")+'})()'
        $level=[double]$engine.Evaluate($js).ToString()
        if($level -ne $expected){throw "Bad level $level for $case"}
        for($i=0;$i -lt 6;$i++){
            $calc=[NCalc.Expression]::new($items[$i].Bindings.BackgroundColor.Formula.Expression,[NCalc.EvaluateOptions]::NoCache)
            $calc.Parameters['variable.RallyShift']=$level
            $color=if($expected -eq 7){$colors[5]}elseif($expected -gt $i){$colors[$i]}else{'#FF000000'}
            if($calc.Evaluate() -ne $color){throw "$name RPM $case failed at $i"}
        }
    }
    foreach($i in 6,7,8,9,10){
        if($items[$i].Font -ne 'Exo 2' -or $items[$i].FontWeight -ne 'Bold'){throw 'Font mismatch'}
        if($i -eq 8){continue}
        foreach($value in '','5','GO','-1.25','+0.84'){
            $calc=[NCalc.Expression]::new($items[$i].Bindings.Visible.Formula.Expression,[NCalc.EvaluateOptions]::NoCache)
            $calc.Parameters['variable.StartCue']=$value
            $calc.Parameters['variable.SplitText']=$value
            if($calc.Evaluate() -ne (($i -lt 9) -eq ($value -eq ''))){throw "Bad visibility $i"}
        }
    }
    if([timespan]::FromMilliseconds(132239).ToString($items[6].Bindings.Text.FormatString) -ne '2:12.23'){throw 'Incorrect time'}
    "$name passed"
}
