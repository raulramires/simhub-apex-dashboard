param([string]$Snapshots,[string]$ReplaySamples)
$ErrorActionPreference='Stop'
$sim='C:\Program Files (x86)\SimHub'
[void][Reflection.Assembly]::LoadFrom("$sim\Jint.dll")
[void][Reflection.Assembly]::LoadFrom("$sim\NCalc.dll")
foreach($device in 'DT8','Waykron 7'){
 $name="Apex Oval $device"
 $doc=Get-Content "$PSScriptRoot\..\$name\$name.djson" -Raw -Encoding UTF8|ConvertFrom-Json -AsHashtable
 $engine=[Jint.Engine]::new()
 $data=@{Position=4;Gear='5';SpeedKmh=297;Rpms=8380;Fuel=32.6;CurrentLap=128;SessionTimeLeft='00:27:54';LastLapTime=29.842;BestLapTime=29.611;SessionTypeName='Race'
 'ApexFuel.Sample'='1.42|5L AVG';'PersistantTrackerPlugin.DriverAhead_01_Position'=3;'PersistantTrackerPlugin.DriverBehind_01_Position'=5}
 $t='DataCorePlugin.GameRawData.Telemetry.'
 $s='DataCorePlugin.GameRawData.SessionData.'
 foreach($pair in @{SessionNum=1;SessionTime=245;SessionLapsTotal=160;LapDistPct=.5;IsOnTrack=1;WaterTemp=96;OilTemp=112;AirTemp=23;TrackTempCrew=38;OilPress=4.7;dcBrakeBias=57.2;PlayerCarMyIncidentCount=2;PlayerCarSLShiftRPM=8800}.GetEnumerator()){$data[$t+$pair.Key]=$pair.Value}
 $data[$s+'DriverInfo.DriverCarRedLine']=9000
 $data[$s+'DriverInfo.DriverPitTrkPct']=.555
 $data[$s+'WeekendInfo.TrackLength']='3 km'
 $data[$s+'WeekendInfo.TrackPitSpeedLimit']='55 mph'
 $null=$engine.Execute('var p,roots={};var reads={};function $prop(k){reads[k]=(reads[k]||0)+1;return p[k];}function timespantoseconds(x){return x;}function drivergaptoplayer(x){return x===3?.184:.096;}')
 $script='function frame(){'
 foreach($v in $doc.Variables.DashboardVariables){
   $key=$v.VariableName
   $script+="p['variable.$key']=(function(root){"+$v.ValueExpression.Expression+"})(roots.$key||(roots.$key={}));"
 }
 $null=$engine.Execute($script+'}')
 function Bind($item){
   foreach($key in $item.Bindings.Keys){
     $b=$item.Bindings[$key];$e=$b.Formula.Expression
     if($b.Formula.Interpreter -eq 1){$val=$engine.Evaluate('(function(root){'+$e+'})({})').ToObject()}
     else{
       $calc=[NCalc.Expression]::new($e,[NCalc.EvaluateOptions]::NoCache)
       foreach($m in [regex]::Matches($e,'\[([^\]]+)\]')){
          $k=$m.Groups[1].Value
          if(!$props.ContainsKey($k)){throw "Missing $k"}
          $calc.Parameters[$k]=$props[$k]
       }
       $val=$calc.Evaluate()
       if($b.FormatString -and $e -ne '[SessionTimeLeft]'){$val=$val.ToString($b.FormatString,[CultureInfo]::InvariantCulture)}
     }
     $item[$key]=$val
   }
 }
 $fuelCaption=$doc.Screens[1].Items[2].Childrens | Where-Object Name -eq 'FUEL (L) caption'
 $colorCheck=[NCalc.Expression]::new($fuelCaption.Bindings.TextColor.Formula.Expression,[NCalc.EvaluateOptions]::NoCache)
 foreach($label in '#FFA6BBCB','#FFFFA34F','#FF9EC9EC','#FFE4C780','#FFBCC9D7'){
   $colorCheck.Parameters['variable.ApexLabel']=$label
   foreach($low in 0,1){
     $colorCheck.Parameters['variable.OvalLow']=$low
     $expectedColor=if($low){'#FFF7FBFF'}else{$label}
     if($colorCheck.Evaluate() -ne $expectedColor){throw "Fuel warning caption $device $label"}
   }
 }
 $limit=if($device -eq 'DT8'){400}else{484}
 $race,$caution=$doc.Screens[1].Items[4..5]
 foreach($part in 'Face','Needle','Mark','Hub',' illuminated band',' red zone'){
   $normal=$race.Childrens|Where-Object Name -eq "Race$part"
   $flagged=$caution.Childrens|Where-Object Name -eq "Caution$part"
   if(!$normal -or !$flagged){throw "Missing dial part $part"}
   foreach($prop in 'Left','Top','Width','Height','MinAngle','MaxAngle'){
     if($normal[$prop] -ne $flagged[$prop]){throw "$device $part changed $prop under yellow"}
   }
 }
 foreach($layer in $doc.Screens[1].Items[4..5]){
   $gear=$layer.Childrens|Where-Object Name -eq 'Gear'
   $size=if($device -eq 'DT8'){112}else{138}
   $lift=if($device -eq 'DT8'){6}else{7}
   if($gear.FontSize -ne $size -or $gear.Top+$gear.Height/2+$lift -ne $limit/2){throw "Gear size or alignment $device"}
   $hub=$layer.Childrens|Where-Object Name -like '*Hub'
   foreach($symbol in 'R','N','0','1','2','3','4','5','6','7','8','9'){
     $props=@{Gear=$symbol;'variable.ApexGear'='#FFCDFF38'}
     $null=$engine.Execute('p='+($props|ConvertTo-Json -Compress)+';')
     Bind $gear
     $dx=$gear.Left+$gear.Width/2-[math]::Round($hub.Left+$hub.Width/2)
     if($gear.Text -ne $symbol -or $dx -ne 0 -or $gear.Bindings.Contains('Left')){throw "$device $symbol gear offset $dx"}
   }
   $centers=@{}
   foreach($a in $layer.Childrens){
     if($a.Top -lt 0 -or $a.Top+$a.Height -gt $limit){throw "$device bounds: $($a.Name)"}
     $centers[$a.Name]=$a.Left+$a.Width/2
     if($a.Name -eq 'RaceFace' -and ($a.Top -lt 8 -or $a.Top*2+$a.Height -ne $limit)){throw 'Dial clearance'}
   }
   foreach($key in 'Air','Track'){
     $value=if($key -eq 'Air'){'Laps to go'}else{'Stint laps'}
     foreach($other in "$key temperature","$key race label",$value){
       if($centers[$other] -ne $centers["$key label"]){throw "Misaligned: $other"}
     }
   }
 }
 $colors=@{}
 foreach($case in 'race','carbon','arctic','white','british','yellow','local','restart','target','near','over','stop','missing','garage','shift','hot','pace','fcy','closed','base','bb','bbpit','blink'){
   $data[$t+'SessionTime']+=0.2
   $data[$t+'SessionState']=if($case -eq 'pace'){3}else{4}
   $data[$t+'PitsOpen']=$case -notin 'fcy','closed'
   $data[$t+'dcBrakeBias']=if($case -eq 'bb'){62.5}elseif($case -eq 'bbpit'){62.7}else{57.2}
   if($case -in 'pace','fcy','closed','base','bb','bbpit','blink'){
     $data[$s+'DriverInfo.DriverCarRedLine']=8000
     $data[$t+'PlayerCarSLShiftRPM']=7000
     $data[$t+'PlayerCarSLLastRPM']=7500
     $data[$t+'PlayerCarSLBlinkRPM']=7800
     $data.Rpms=if($case -eq 'blink'){7830}else{5100}
     $data.Gear='2'
   }
   $data['ApexFuel.OvalTheme']=if($case -in 'carbon','arctic','white','british'){$case}else{'original'}
   $data[$t+'SessionFlags']=if($case -in 'yellow','over','stop','closed','fcy'){16384}elseif($case -eq 'restart'){16896}elseif($case -eq 'local'){8}elseif($case -eq 'pace'){512}else{4}
   $pit=$case -in 'target','near','over','stop','missing','garage','closed','bbpit'
   $data[$t+'OnPitRoad']=[int]$pit
   $data[$t+'IsOnTrack']=[int]($case -ne 'garage')
   $data[$t+'PlayerCarInPitStall']=[int]($case -eq 'stop')
   $data['ApexFuel.OvalImperial']=[int]($case -in 'over','near','arctic')
   $data['ApexFuel.OvalShift']=if($case -eq 'shift'){8300}else{0}
   $data['ApexFuel.OvalRedline']=if($case -eq 'shift'){8500}else{0}
   $data['ApexFuel.OvalLimitKmh']=if($case -eq 'near'){90}else{0}
   $data[$s+'WeekendInfo.TrackPitSpeedLimit']=if($case -eq 'missing'){''}else{'55 mph'}
   $data[$t+'WaterTemp']=if($case -eq 'hot'){122}else{96}
   $data.SpeedKmh=switch($case){near{89} over{93} stop{0} closed{89} bbpit{99} target{85.3} default{297}}
   $null=$engine.Execute('reads={};p='+($data|ConvertTo-Json -Compress)+';frame();')
   $props=$engine.Evaluate('JSON.stringify(p)').ToString()|ConvertFrom-Json -AsHashtable
   $groups=$doc.Screens[1].Items
   foreach($g in $groups){Bind $g;if($g.Visible){foreach($a in $g.Childrens){Bind $a}}}
   if($case -eq 'bb' -and !$groups[7].Visible){throw 'BB hidden'}
   if($case -eq 'bbpit' -and $groups[7].Visible){throw 'BB over pit'}
   if($case -eq 'blink' -and $props['variable.OvalStage'] -ne 4){throw 'Blink'}
   $active=@($groups[4..6]|Where-Object Visible)
   $expected=if($pit -and $case -ne 'garage'){'Oval pit guide'}elseif($case -in 'yellow','local','fcy','restart'){'Caution'}else{'Green running'}
   if($active.Count -ne 1 -or $active[0].Name -ne $expected){throw "Layers $case"}
   if($expected -eq 'Caution'){
     $flag=$caution.Childrens|Where-Object Name -eq 'Caution type'
     $wanted=if($case -eq 'local'){'YELLOW'}elseif($case -eq 'restart'){'ONE TO GREEN'}else{'FCY'}
     if($flag.Text -ne $wanted -or $flag.Top+$flag.Height -gt 36){throw "Caution label $case"}
   }
   $reads=$engine.Evaluate('JSON.stringify(reads)').ToString()|ConvertFrom-Json -AsHashtable
   foreach($key in 'AirTemp','TrackTempCrew','WaterTemp','OilTemp','SessionFlags','PlayerCarSLShiftRPM'){
      if([int]$reads[$t+$key] -ne [int]($case -ne 'shift' -or $key -ne 'PlayerCarSLShiftRPM')){throw "Unexpected read count for $key"}
   }
   if($expected -ne 'Oval pit guide' -and $reads[$s+'WeekendInfo.TrackPitSpeedLimit']){throw 'Pit lookup outside pit lane'}
   if($expected -eq 'Oval pit guide'){
     $pointer=$active[0].Childrens|Where-Object Name -eq PitPointer
     if($pointer.Visible -ne ($case -ne 'missing')){throw 'Pointer visibility'}
   }
   $parts=$props['variable.OvalPit'].Split('|')
   $title=@{target='ON TARGET';near='NEAR LIMIT';over='SLOW DOWN';missing='CHECK LIMIT'}[$case]
   if($title -and $parts[0] -ne $title){throw "$case $parts"}
   if($case -eq 'stop' -and $parts[10] -ne 'STOP'){throw 'Stop'}
   if($case -eq 'shift' -and ($props['variable.OvalAlert'] -ne 'SHIFT' -or $props['variable.OvalRed'] -ne 8500)){throw 'Override'}
   if($case -eq 'hot' -and $props['variable.OvalAlert'] -ne 'WATER TEMP'){throw 'Water'}
   if($props['variable.ApexFuel'] -notlike '+13.55|*|1.42|23.0|5L AVG|0'){throw 'Fuel'}
   $colors[$props['variable.ApexGear']]=1
   if($Snapshots){$doc|ConvertTo-Json -Depth 40 -Compress|Set-Content "$Snapshots/$device-$case.json" -Encoding utf8}
 }
 if($colors.Count -ne 5){throw 'Theme'}
 "$name passed 23 scenarios"
 if($ReplaySamples){
   foreach($sample in Get-ChildItem -LiteralPath $ReplaySamples -File -Filter '*.json'){
     $raw=Get-Content -LiteralPath $sample.FullName -Raw
     $props=$raw|ConvertFrom-Json -AsHashtable
     $null=$engine.Execute('p='+$raw+';')
     foreach($g in $doc.Screens[1].Items){
       Bind $g
       if($g.Visible){foreach($a in $g.Childrens){Bind $a}}
     }
     if($Snapshots){$doc|ConvertTo-Json -Depth 40 -Compress|Set-Content "$Snapshots/Daytona-$device-$($sample.BaseName).json" -Encoding utf8}
   }
 }
}
