// node Oval/replay.cjs <daytona.ndjson> (created with extract.py)
const fs=require('node:fs'),assert=require('node:assert/strict');
const rows=fs.readFileSync(process.argv[2],'utf8').trim().split('\n').map(JSON.parse);
assert.equal(rows.length,22762);
const T='DataCorePlugin.GameRawData.Telemetry.',S='DataCorePlugin.GameRawData.SessionData.';
for(const device of ['DT8','Waykron 7']){
 const name='Apex Oval '+device;
 const dash=JSON.parse(fs.readFileSync(__dirname+'/../'+name+'/'+name+'.djson','utf8'));
 const p={SessionTypeName:'Race',CarModel:'Toyota Tundra TRD Pro',EngineIgnitionOn:true};
 const read=k=>p[k],v=k=>p['variable.Oval'+k];
 const functions=dash.Variables.DashboardVariables.map(a=>['variable.'+a.VariableName,
   Function('root','$prop','timespantoseconds',a.ValueExpression.Expression).bind(null,{},read,x=>x)]);
 const frame=()=>{for(const [k,fn] of functions)p[k]=fn()};
 const items=dash.Screens[1].Items.flatMap(g=>g.Childrens);
 if(device==='Waykron 7')assert.equal(items.find(a=>a.Name==='RPM value').MinimumRefreshIntervalMS,0);
 const checks={pace:0,ready:0,green:0,closed:0,fcy:0,stop:0,exit:0,hold:0,shift:0,blink:0,red:0};
 const samples={pace:65,shift:143.95,racing:168,overspeed:202,second:225,caution:350,closed:368,stop:378};
 const pitItems=dash.Screens[1].Items[6].Childrens
 const visible=name=>Function('$prop',pitItems.find(i=>i.Name===name).Bindings.Visible.Formula.Expression)
 const exitVisible=visible('Pit exit'),captionVisible=visible('Box caption')
 const keys=Object.keys(rows[0]).map(k=>[k,T+k]);
 for(const x of rows){
   for(const [k,dst] of keys)p[dst]=x[k];
   for(const k of ['DriverCarRedLine','DriverCarSLShiftRPM','DriverPitTrkPct','DriverCarGearNumForward'])p[S+'DriverInfo.'+k]=+x[k];
   for(const k of ['TrackLength','TrackPitSpeedLimit'])p[S+'WeekendInfo.'+k]=x[k];
   p[S+'CarSetup.Chassis.Front.FrontBrakeBias']=x.FrontBrakeBias;
   Object.assign(p,{Rpms:x.RPM,CurrentLap:x.Lap,Gear:x.Gear,SpeedKmh:x.Speed*3.6,IsInPitLane:+x.OnPitRoad,
      LastLapTime:x.LapLastLapTime,BestLapTime:x.LapBestLapTime,Fuel:x.FuelLevel});
   frame();
   const t=x.SessionTime-rows[0].SessionTime,alert=v('Alert'),pit=v('Pit').split('|');
   assert.equal(v('RPM'),x.RPM);assert.equal(v('Red'),8000);assert.equal(v('Scale'),9000);
   assert.equal(v('Shift'),7000);assert.equal(v('BB'),'62.5%');assert.equal(v('BBPopup'),0);
   assert.equal(v('Stage'),[6500,7000,7500,7800,8000].filter(r=>x.RPM>=r).length);
   if(x.IsOnTrack&&!x.OnPitRoad){
     assert.equal(v('Air'),Math.round(x.AirTemp));
     assert.equal(v('Track'),Math.round(x.TrackTempCrew));
     assert.equal(v('Laps').split('|')[1],String(x.SessionLapsTotal-Math.max(0,x.Lap)));
   }
   if(process.argv[3]&&device==='DT8'){
     for(const [sample,sec] of Object.entries(samples)){
       if(t<sec)continue;
       fs.writeFileSync(require('path').join(process.argv[3],sample+'.json'),JSON.stringify({...p,Position:x.PlayerCarPosition}));
       delete samples[sample];
     }
   }
   if(!x.IsOnTrack||x.RPM<500)assert.equal(alert,'');
   if(x.Gear===4)assert.notEqual(alert,'SHIFT');
   if(alert==='SHIFT')checks.shift++;
   if(v('Stage')===4)checks.blink++;
   if(alert==='REDLINE')checks.red++;
   if(t>32&&t<122){assert.equal(v('Flag'),8);checks.pace++}
   if(t>123&&t<138){assert.equal(v('Flag'),10);checks.ready++}
   if(t>139&&t<302){assert.equal(v('Flag'),6);checks.green++}
   if(t>303&&x.IsOnTrack){assert.equal(v('Flag'),2);assert.equal(v('Access'),'PITS CLOSED');checks.fcy++}
   if(t>198&&t<216){assert.notEqual(pit[10],'STOP');assert.notEqual(pit[10],'—')}
   assert.equal(exitVisible(read),pit[9]==='PIT EXIT')
   assert.equal(captionVisible(read),pit[9]!=='PIT EXIT')
   if(t>2&&t<30){assert.equal(pit[9],'PIT EXIT');checks.exit++}
   if(t>367&&x.IsOnTrack){assert.equal(v('Access'),'PITS CLOSED');checks.closed++}
   if(pit[10]==='STOP'){assert(t>376&&p.SpeedKmh<=10);checks.stop++}
   if(pit[0]==='WAS OVER'){assert(p.SpeedKmh<=96.56);checks.hold++}
   if(x.OnPitRoad&&x.IsOnTrack&&p.SpeedKmh>96.561)assert.equal(pit[0],'SLOW DOWN');
   if(t>200&&t<201)assert.equal(v('Time').slice(0,5),'00:01');
 }
 for(const value of Object.values(checks))assert(value>0);
 console.log(name,rows.length,JSON.stringify(checks));
 function sample(t,bias,extra={}){
   Object.assign(p,{[T+'SessionTime']:t,[T+'IsOnTrack']:1,[T+'OnPitRoad']:0,IsInPitLane:0,
    [T+'EngineWarnings']:0,[T+'SessionFlags']:0,[T+'dcBrakeBias']:bias,[T+'PitsOpen']:true,
    Rpms:5000,Gear:2,EngineIgnitionOn:true},extra);frame();
 }
 sample(0,57);assert.equal(v('BBPopup'),0);
 sample(.1,57.2);assert.equal(v('BB'),'57.2%|1');
 sample(.9,57.3);assert.equal(v('BB'),'57.3%|1');
 sample(1.8,57.3);sample(2.7,57.3);assert.equal(v('BBPopup'),1);
 sample(2.91,57.3);assert.equal(v('BBPopup'),0);
 sample(3,0);assert.equal(v('BBPopup'),0);
 sample(3.1,58);assert.equal(v('BBPopup'),0);
 sample(3.2,58,{[T+'EngineWarnings']:4});assert.equal(v('Alert'),'OIL PRESS');
 sample(3.3,58,{[T+'EngineWarnings']:2});assert.equal(v('Alert'),'FUEL PRESS');
 sample(3.4,58,{[T+'EngineWarnings']:4,EngineIgnitionOn:false});assert.equal(v('Alert'),'');
 sample(4,58,{[T+'PitsOpen']:false});sample(5,58);assert.equal(v('Access'),'PITS OPEN');
 sample(10,58,{[T+'SessionFlags']:512});assert.equal(v('Access'),'');assert.equal(v('Flag'),9);
 sample(11,58,{[T+'SessionLapsTotal']:32767,[T+'SessionTimeRemain']:125});assert.equal(v('Time'),'00:02:05');
}
