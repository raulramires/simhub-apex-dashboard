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
    }
    $styles=Get-Content "$PSScriptRoot/Styles.json" -Raw|ConvertFrom-Json
    $layoutExpr=($doc.Variables.DashboardVariables | Where-Object VariableName -eq RallyLayout).ValueExpression.Expression
    $cache=@{}
    function Resolve-Binding($binding){
        $source=$binding.Formula.Expression
        if(!$cache.ContainsKey($source)){
            $cache[$source]=[NCalc.Expression]::new($source,[NCalc.EvaluateOptions]::NoCache)
        }
        $calc=$cache[$source]
        $calc.Parameters['variable.RallyLayout']=$layout
        $calc.Parameters['variable.StartCue']=$cueText
        $calc.Parameters['variable.RallyShift']=$step
        if($layout -ge 0){
            for($j=0;$j -lt 6;$j++){$calc.Parameters["ApexFuel.RallyColor$j"]=$palette[$j]}
        }
        return $calc.Evaluate()
    }
    foreach($inputValue in 'undefined','null','false','-1','7','0','1','2','3','4','5'){
        $js='(function(){function $prop(k){return '+$inputValue+';}'+$layoutExpr+'})()'
        $layout=[int]$engine.Evaluate($js).ToString()
        $expectedLayout=if($inputValue -match '^[0-5]$'){[int]$inputValue}else{-1}
        if($layout -ne $expectedLayout){throw "Bad layout fallback $inputValue"}
    }
    foreach($layout in -1..5){
        $index=[Math]::Max(0,$layout)
        $startCue=$items | Where-Object Name -eq 'Start cue'
        foreach($cueText in 'GO','5'){
            $cueColor=if($cueText -eq 'GO'){'#FF40F58A'}else{'#FFFFCA01'}
            if((Resolve-Binding $startCue.Bindings.TextColor) -ne $cueColor){throw 'Start cue color'}
            $size=Resolve-Binding $startCue.Bindings.FontSize
            $normal=if($doc.BaseWidth -eq 1280){270}else{400}
            $expected=if($layout -in 4,5){[Math]::Round($normal*.81)}elseif($normal -eq 400 -and $cueText -eq 'GO' -and $index -in 0,3){240}else{$normal}
            if($size -ne $expected){throw "Start size $name $layout $cueText $size"}
        }
        for($group=0;$group -lt 6;$group++){
            if((Resolve-Binding $items[$group].Bindings.Visible) -ne ($group -eq $index)){throw 'Bad group visibility'}
        }
        foreach($obj in $items[7..11]){
            if($obj.Left*2+$obj.Width -ne $doc.BaseWidth){throw "Off center $($obj.Name)"}

            foreach($key in 'Top','Height','FontSize','ShadowBlur'){
                if($obj.Bindings.$key){
                    if($obj.Name -eq 'Split difference' -and $key -eq 'FontSize'){
                        $expr=$obj.Bindings.FontSize.Formula.Expression
                        foreach($diff in '-1.25','+0.84','+123.45','-1234.56','+12345.67'){
                            $size=[double]$engine.Evaluate("(function(){function `$prop(){return '$diff';}"+$expr+"})()").ToString()
                            if($size*($diff.Length*.608-.4) -gt $obj.Width-12){throw "Split overflow $diff"}
                            if($diff.Length -le 7 -and $size -ne $obj.FontSize){throw 'Normal split size'}
                        }
                        continue
                    }
                    $val=Resolve-Binding $obj.Bindings.$key
                    if($key -eq 'ShadowBlur' -and (($val -gt 0) -ne ($layout -eq 1))){throw "Unexpected shadow on layout $layout"}
                    if($val -lt 0 -or $val -gt $doc.BaseHeight){throw "Invalid $key for $layout"}
                }
            }
        }
        foreach($palette in $styles.Colors){
            if($layout -lt 0){$palette=$colors}
            foreach($step in 0..7){
                $cover=Resolve-Binding $items[6].Bindings.Visible
                if($cover -ne ($step -eq 7 -or ($step -eq 6 -and $index -ne 0))){throw 'Incorrect shift overlay'}
                if($cover){
                    $expectedColor=if($step -eq 7){$colors[5]}else{$palette[5]}
                    if((Resolve-Binding $items[6].Bindings.BackgroundColor) -ne $expectedColor){throw 'Incorrect shift color'}
                }
                foreach($band in $items[$index].Childrens){
                    if($band.Name -notmatch '^RPM (\d+)%'){throw 'Invalid RPM band'}
                    $slot=([int]$Matches[1]-75)/5
                    $expectedColor=if($step -gt $slot){$palette[$slot]}else{'#FF000000'}
                    if((Resolve-Binding $band.Bindings.BackgroundColor) -ne $expectedColor){throw "Bad color $layout $step $slot"}
                    if($band.Left -lt 0 -or $band.Top -lt 0 -or ($band.Left+$band.Width) -gt $doc.BaseWidth -or ($band.Top+$band.Height) -gt $doc.BaseHeight){throw 'Band out of bounds'}
                }
            }
            if($layout -lt 0){break}
        }
    }
    "$name passed 36 palette/layout combinations, standalone, RPM thresholds and redline overrides"
    $panel=$items[12]
    $back,$title,$result,$warning=$panel.Childrens
    if($back.BackgroundColor -ne '#FF000000' -or $back.Width -ne $doc.BaseWidth -or $back.Height -ne $doc.BaseHeight){throw 'Incomplete finish overlay'}
    if($result.Bindings.Text.Formula.Expression -ne '[variable.StageClock]' -or $warning.Text -ne 'STOP BY MARSHAL'){throw 'Finish content mismatch'}
    if($doc.BaseWidth -eq 1024){
        $formula=$result.Bindings.FontSize.Formula.Expression
        foreach($time in '7:32.02','1439:59.99'){
            $actual=$engine.Evaluate("(function(){function `$prop(){return '$time';}"+$formula+"})()").ToString()
            $expected=if($time.Length -ge 10){176}else{190}
            if([int]$actual -ne $expected){throw 'Finish time width'}
        }
    }
    foreach($state in -1,0,1,2){
        $height=[NCalc.Expression]::new($result.Bindings.Height.Formula.Expression,[NCalc.EvaluateOptions]::NoCache)
        $height.Parameters['variable.StageFinish']=$state
        $end=if($state -eq 1){$warning.Top}else{$doc.BaseHeight}
        if($result.Top+$height.Evaluate() -ne $end -or $result.Top -ne $title.Height){throw 'Finish time alignment'}
        foreach($control in $panel,$warning){
            $calc=[NCalc.Expression]::new($control.Bindings.Visible.Formula.Expression,[NCalc.EvaluateOptions]::NoCache)
            $calc.Parameters['variable.StageFinish']=$state
            $expected=if($control -eq $panel){$state -gt 0}else{$state -eq 1}
            if($calc.Evaluate() -ne $expected){throw "Finish visibility $state"}
        }
    }
    $items=$items[7..11]
    foreach($i in 0..4){
        if($items[$i].Font -ne 'Apex Display' -or $items[$i].FontWeight -ne 'Bold'){throw 'Font mismatch'}
        if($i -eq 2){continue}
        foreach($value in '','5','GO','-1.25','+0.84'){
            $calc=[NCalc.Expression]::new($items[$i].Bindings.Visible.Formula.Expression,[NCalc.EvaluateOptions]::NoCache)
            $calc.Parameters['variable.StartCue']=$value
            $calc.Parameters['variable.SplitText']=$value
            if($calc.Evaluate() -ne (($i -lt 3) -eq ($value -eq ''))){throw "Bad visibility $i"}
        }
    }
    if($items[0].Bindings.Text.Formula.Expression -ne '[variable.StageClock]'){throw 'Stage clock disconnected'}
    $timer=($doc.Variables.DashboardVariables|Where-Object VariableName -eq StageClock).ValueExpression.Expression
    $script=Get-Content "$PSScriptRoot/TestClock.js" -Raw
    $finish=($doc.Variables.DashboardVariables|Where-Object VariableName -eq StageFinish).ValueExpression.Expression
    [void]$engine.Execute($script.Replace('__CLOCK__',$timer).Replace('__FINISH__',$finish.Replace('Date.now()','testNow')))
    "$name passed"
}
