// @OvalUS
return Number($prop('ApexFuel.OvalImperial'))===1?1:0;
// @OvalClock
return Number($prop('DataCorePlugin.GameRawData.Telemetry.SessionTime'))||0;
// @OvalState
return Number($prop('DataCorePlugin.GameRawData.Telemetry.SessionState'))||0;
// @OvalInCar
return Number($prop('DataCorePlugin.GameRawData.Telemetry.IsOnTrack'))===1?1:0;
// @OvalFlags
return Number($prop('DataCorePlugin.GameRawData.Telemetry.SessionFlags'))|0;
// @OvalFlag
var flags=$prop('variable.OvalFlags'),state=$prop('variable.OvalState');
if(flags&0x10)return 3;
if(flags&1)return 4;
if(flags&0xc000)return 2;
if((flags&0x108)||Number($prop('Flag_Yellow'))===1)return 1;
if(flags&2)return 5;
if(flags&0x20)return 7;
if(flags&4)return 6;
if(flags&0x400)return 10;
if(flags&0x200)return state===2||state===3?8:9;
if(state===2||state===3)return 8;
return state===4||Number($prop('Flag_Green'))===1?6:0;
// @OvalAccess
var open=$prop('DataCorePlugin.GameRawData.Telemetry.PitsOpen'),t=$prop('variable.OvalClock');
if(open==null||open===''||!$prop('variable.OvalInCar')||t<root.t){root.was=null;root.end=0;}
root.t=t;
if(open==null||open===''||!$prop('variable.OvalInCar'))return '';
var closed=Number(open)===0;
if(root.was&&!closed)root.end=t+4;
root.was=closed;
return closed?'PITS CLOSED':t<root.end?'PITS OPEN':'';
// @OvalTotal
return Number($prop('DataCorePlugin.GameRawData.Telemetry.SessionLapsTotal'))||0;
// @OvalTimed
var total=$prop('variable.OvalTotal');
return total>0&&total<10000&&String($prop('SessionTypeName')).toLowerCase()==='race'?0:1;
// @OvalTime
var t=$prop('variable.OvalClock'),state=$prop('variable.OvalState'),sec;
if($prop('variable.OvalTimed')){
 var remain=$prop('DataCorePlugin.GameRawData.Telemetry.SessionTimeRemain');
 if(remain==null||remain<0||remain>=604800)return '--:--:--';
 sec=Math.floor(remain);
}else{
 if(state<4||t<root.t){root.start=null;root.sec=null;}
 root.t=t;
 if(state<4)return '00:00:00';
 if(root.start==null){
  var total=Number($prop('DataCorePlugin.GameRawData.Telemetry.SessionTimeTotal'));
  var left=$prop('DataCorePlugin.GameRawData.Telemetry.SessionTimeRemain');
  root.start=t-(left!=null&&left>=0&&total>=left&&total-left<=t?total-left:0);
 }
 sec=Math.floor(Math.max(0,t-root.start));
}
function pad(v){return v<10?'0'+v:String(v);}
if(root.sec!==sec){
 root.sec=sec;root.display=pad(Math.floor(sec/3600))+':'+pad(Math.floor(sec/60)%60)+':'+pad(sec%60);
}
return root.display;
// @OvalRed
var v=Number($prop('ApexFuel.OvalRedline'));
if(!(v>0))v=Number($prop('DataCorePlugin.GameRawData.SessionData.DriverInfo.DriverCarRedLine'));
if(!(v>0))v=Number($prop('CarSettings_RedLineRPM'));
return v>0?v:0;
// @OvalShift
var v=Number($prop('ApexFuel.OvalShift'));
if(!(v>0))v=Number($prop('DataCorePlugin.GameRawData.Telemetry.PlayerCarSLShiftRPM'));
if(!(v>0))v=Number($prop('DataCorePlugin.GameRawData.SessionData.DriverInfo.DriverCarSLShiftRPM'));
if(!(v>0))v=Number($prop('CarSettings_RedLineRPM'));
return v>0?v:Number($prop('variable.OvalRed'))||0;
// @OvalRPM
return Math.max(0,Number($prop('Rpms'))||0);
// @OvalScale
var red=$prop('variable.OvalRed');
return red>0&&red<=8000&&$prop('variable.OvalShift')<=9000?9000:10000;
// @OvalStage
var rpm=$prop('variable.OvalRPM'),red=$prop('variable.OvalRed'),shift=$prop('variable.OvalShift');
if(red>0&&rpm>=red)return 5;
if(!(shift>0))return Number($prop('CarSettings_RPMRedLineReached'))===1?3:0;
if($prop('ApexFuel.OvalShift')>0)return rpm>=shift?3:rpm>=shift-300?1:0;
if(rpm<shift){
 var first=Number($prop('DataCorePlugin.GameRawData.Telemetry.PlayerCarSLFirstRPM'));
 return rpm>=(first>0&&first<shift?first:shift-300)?1:0;
}
var last=Number($prop('DataCorePlugin.GameRawData.Telemetry.PlayerCarSLLastRPM'));
if(!(last>=shift&&(!(red>0)||last<red)))last=shift;
if(rpm<last)return 2;
var blink=Number($prop('DataCorePlugin.GameRawData.Telemetry.PlayerCarSLBlinkRPM'));
return blink>last&&rpm>=blink?4:3;
// @OvalBand
var stage=$prop('variable.OvalStage'),yellow=$prop('variable.OvalFlag');
var caution=yellow===1||yellow===2;
if(stage>=4)return '#FFFF3727';
if(stage===3)return caution?'#FFAA3300':'#FFFF831F';
if(stage===2)return caution?'#FF814100':'#FFFFCA24';
if(stage===1)return caution?'#FF44320E':'#FFFFED72';
return caution?'#FF090D0D':$prop('variable.ApexGear');
// @OvalAlert
if(!$prop('variable.OvalInCar'))return '';
var warnings=Number($prop('DataCorePlugin.GameRawData.Telemetry.EngineWarnings'))|0;
var ignition=$prop('EngineIgnitionOn');
if((warnings&8)||$prop('variable.OvalRPM')<500||ignition===false||ignition===0||ignition==='0')return '';
if((warnings&1)||Number($prop('variable.OvalWater'))>=120)return 'WATER TEMP';
if(warnings&4)return 'OIL PRESS';
if(warnings&2)return 'FUEL PRESS';
if(Number($prop('variable.OvalOil'))>=130)return 'OIL TEMP';
var stage=$prop('variable.OvalStage');
if(stage===5)return 'REDLINE';
if(stage<3)return '';
var top=Number($prop('DataCorePlugin.GameRawData.SessionData.DriverInfo.DriverCarGearNumForward'));
if(top>0&&Number($prop('Gear'))>=top)return '';
return 'SHIFT';
// @OvalBB
function parse(v){var n=parseFloat(String(v).replace(',','.'));return n>0&&n<100?n:0;}
var v=Number($prop('DataCorePlugin.GameRawData.Telemetry.dcBrakeBias')),source=1;
if(!(v>0&&v<100)){v=Number($prop('BrakeBias'));if(!(v>0&&v<100))v=0;source=2;}
if(!v){
 var setup=$prop('DataCorePlugin.GameRawData.SessionData.CarSetup.Chassis.Front.FrontBrakeBias');
 if(root.setup!==setup){root.setup=setup;root.fixed=parse(setup);}
 v=root.fixed;source=3;
}
var t=$prop('variable.OvalClock'),car=$prop('CarModel'),live=$prop('variable.OvalInCar')&&v>0;
var n=v?Math.round(v*10):0;
if(!live||!root.live||root.car!==car||source!==root.source||t<root.t||t-root.t>1)root.until=0;
else if(source!==3&&n!==root.n)root.until=t+2;
if(n!==root.n){root.n=n;root.label=n?(n/10).toFixed(1)+'%':'—';}
root.car=car;root.t=t;root.source=source;root.live=live;
return t<root.until?root.label+'|1':root.label;
// @OvalBBPopup
return String($prop('variable.OvalBB')).slice(-2)==='|1'?1:0;
// @OvalLaps
var lap=Number($prop('CurrentLap'));
var total=$prop('variable.OvalTotal');
if(!(lap>=1))return $prop('variable.OvalTimed')?'—|—':'0 / '+total+'|'+total;
var estimated=false;
if(String($prop('SessionTypeName')).toLowerCase()!=='race')return lap+'|—';
if(!(total>=lap&&total<10000)){
 var time=$prop('DataCorePlugin.GameRawData.Telemetry.SessionTimeRemain');
 var pace=Number($prop('DataCorePlugin.GameRawData.Telemetry.LapBestLapTime'));
 var pos=Number($prop('DataCorePlugin.GameRawData.Telemetry.LapDistPct'));
 if(!(pace>0&&time!=null&&time>=0&&time<604800&&pos>=0&&pos<=1))return lap+'|—';
 total=Math.max(lap,lap-1+Math.ceil(time/pace+pos));estimated=true;
}
return lap+(estimated?'/~':' / ')+total+'|'+(estimated?'~':'')+(total-lap);
// @OvalStint
var lap=Number($prop('CurrentLap')),session=$prop('DataCorePlugin.GameRawData.Telemetry.SessionNum');
var clock=$prop('variable.OvalClock');
var car=$prop('CarModel'),track=$prop('TrackNameWithConfig');
if(root.session!==session||clock<root.clock-.5||lap<root.last||car!==root.car||track!==root.track){
 root.base=null;root.session=session;root.car=car;root.track=track;
}
root.clock=clock;root.last=lap;
if(lap<=1)root.base=0;
if(Number($prop('DataCorePlugin.GameRawData.Telemetry.PlayerCarInPitStall'))===1)root.base=Math.max(0,lap-1);
return lap>=1&&root.base!=null?String(lap-root.base):'—';
// @OvalSpeed
var s=$prop('SpeedKmh');
return s==null||!isFinite(s)?'—':String(Math.round(Math.abs(s)/($prop('variable.OvalUS')==1?1.609344:1)));
// @OvalPit
function n(v){return v==null||v===''||v===false||!isFinite(Number(v))?NaN:Number(v);}
function raw(k){return $prop('DataCorePlugin.GameRawData.Telemetry.'+k);}
function info(k){return $prop('DataCorePlugin.GameRawData.SessionData.'+k);}
function on(v){return v===true||v===1||v==='1'||v==='True'||v==='true';}
if(!(on(raw('OnPitRoad'))||on($prop('IsInPitLane')))||!$prop('variable.OvalInCar')){
 root.served=false;root.hold=0;return '';
}
var t=$prop('variable.OvalClock');
if(t<root.t||t-root.t>1){root.hold=0;root.served=false;}
root.t=t;
var us=$prop('variable.OvalUS')==1,unit=us?1.609344:1;
var speed=Math.abs(n($prop('SpeedKmh')));
if(!isFinite(speed))speed=Math.abs(n(raw('Speed'))*3.6);
var lt=info('WeekendInfo.TrackPitSpeedLimit'),len=info('WeekendInfo.TrackLength');
if(!root.track||root.lt!==lt||root.len!==len){
 root.lt=lt;root.len=len;
 var cap=parseFloat(String(lt).replace(',','.')),km=parseFloat(String(len).replace(',','.'));
 if(/mph/i.test(lt))cap*=1.609344;
 if(/mi/i.test(len))km*=1609.344;else if(/km/i.test(len)||km<100)km*=1000;
 root.track={limit:cap,length:km};
}
var limit=n($prop('ApexFuel.OvalLimitKmh'));
if(!(limit>0))limit=root.track.limit;
if(!(limit>0&&limit<300))limit=n($prop('IRacingExtraProperties.iRacing_PitSpeedLimitKph'));
var buffer=n($prop('ApexFuel.OvalMarginKmh'));
if(!(buffer>=0))buffer=3.218688;
var target=Math.max(0,limit-buffer),gap=limit-speed;
var valid=limit>0&&limit<300,ok=valid&&isFinite(speed);
var state=!ok?3:gap<-.00001?2:gap<buffer && (speed/unit).toFixed(1)!==(target/unit).toFixed(1)?1:0;
var title=['PIT LANE','NEAR LIMIT','SLOW DOWN','CHECK LIMIT'][state];
if(state===0&&Math.abs(speed-target)<.5)title='ON TARGET';
if(!isFinite(speed))title='NO SPEED';
if(state===2)root.hold=t+.55;
else if(ok&&t<root.hold){state=2;title='WAS OVER';}
var c=['#FF02F581','#FFFFCA24','#FFFF483C','#FFA6BBCB'][state];
var q=n(info('DriverInfo.DriverPitTrkPct')),p=n(raw('LapDistPct')),length=root.track.length;
if(!(length>0))length=n($prop('TrackLength'));
var box='—',caption='PIT BOX',bc='#FFF7FBFF',dist=NaN;
if(p<0&&p>-.01)p+=1;else if(p>1&&p<1.01)p-=1;
if(q>=0&&q<=1&&p>=0&&p<=1&&length>0){
 var rel=q-p;if(rel<-.5)rel+=1;if(rel>.5)rel-=1;
 dist=rel*length;
}
var stall=on(raw('PlayerCarInPitStall'))||(speed<=10&&on(raw('PitstopActive')));
if(stall)root.served=true;
if(stall||(!root.served&&Math.abs(dist)<=1&&speed<=10))box='STOP';
else if(root.served||($prop('variable.OvalState')<4&&$prop('variable.OvalState')>0)){
 caption='PIT EXIT';box='';
}
else if(isFinite(dist)){
 if(dist<0)caption='PAST BOX';
 box=Math.round(Math.abs(dist)*(us?3.28084:1))+(us?' ft':' m');
 bc=dist<25?'#FFFF5348':dist<100?'#FFFFCA24':'#FF02F581';
}
function fmt(a){return (a/unit).toFixed(1).replace(/\.0$/,'');}
var flag=$prop('variable.OvalFlag'),yellow=flag==1||flag==2;
var accent=state===2?'#FFED251A':yellow?'#FFFFDA00':state===0?'#FF133128':c;
var fg=state===2?'#FFF7FBFF':yellow||state!==0?'#FF05080B':c;
var span=Math.max(10,buffer/1.609344+2);
var offset=ok?Math.max(0,Math.min(1,(span-gap/1.609344)/(span*1.4))):0;
var text=!ok?'—':Math.abs(gap)<.00001?'AT LIMIT':(Math.abs(gap)/unit).toFixed(1)+(gap<0?' OVER':' UNDER');
return [title,accent,fg,isFinite(speed)?(speed/unit).toFixed(1):'—',state===2?'#FFF7FBFF':c,
 valid?fmt(limit):'—',valid?'TARGET  '+fmt(target):'TARGET  —',text,c,caption,box,bc,
 state===2?'#FF41090D':'#FF05080B',box==='STOP'?'#FFD92523':'#FF111921',
 offset,(span-buffer/1.609344)/(span*1.4),ok?1:0,yellow?'#FFFFDA00':'#FF05080B'].join('|');
