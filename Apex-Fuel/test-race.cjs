const fs=require('fs'), assert=require('assert/strict'), path=require('path')
const base=process.argv[2]||path.join(__dirname,'..')
for(const name of ['Apex DT8','Apex Waykron 7']){
 const d=JSON.parse(fs.readFileSync(path.join(base,name,name+'.djson'),'utf8').replace(/^\uFEFF/,''))
 const vars=d.Variables.DashboardVariables
 function flat(items){return items.flatMap(i=>[i,...flat(i.Childrens||[])])}
 const fields=Object.fromEntries(flat(d.Screens[1].Items).map(i=>[i.Name,i]))
 const data={}, reads={}
 const get=k=>{reads[k]=(reads[k]||0)+1;return data[k]}
 function bind(expr){
  const root={},fn=new Function('$prop','root','timespantoseconds',expr)
  return ()=>fn(get,root,Number)
 }
 const variable=name=>bind(vars.find(v=>v.VariableName===name).ValueExpression.Expression)
 const field=(name,prop='Text')=>bind(fields[name].Bindings[prop].Formula.Expression)
 const times=variable('ApexTimes'),pit=variable('ApexPit'),lap=variable('ApexLap')
 const update=()=>data['variable.ApexTimes']=times()
 const pred=field('Predicted time'),last=field('Last lap time'),best=field('Best lap time')
 const pc=field('Predicted time','TextColor'),lc=field('Last lap time','TextColor')
 const session='PersistantTrackerPlugin.EstimatedLapTime_SessionBestBased',historic='PersistantTrackerPlugin.EstimatedLapTime_AllTimeBestBased'
 const missing='--:--:---',neutral='#FFF7FBFF',green='#FF00FF66',yellow='#FFFFEA00'
 for(const v of [null,'',0,-1,9999,NaN]){
  data[session]=data[historic]=data.LastLapTime=data.BestLapTime=v
  update();assert.deepEqual([pred(),last(),best(),pc(),lc()],[missing,missing,missing,neutral,neutral])
 }
 data[historic]=102.379;update();assert.equal(pred(),'1:42.379');assert.equal(pc(),neutral)
 data[session]=99.001;data.LastLapTime=data.BestLapTime=100.5
 reads[historic]=0;update()
 assert.deepEqual([pred(),last(),best(),pc(),lc()],['1:39.001','1:40.500','1:40.500',green,green])
 assert.equal(reads[historic],0)
 data[session]=data.LastLapTime=101;update();assert.deepEqual([pc(),lc()],[yellow,yellow])
 data[session]=100.5;update();assert.equal(pc(),neutral)
 const dc=field('Live session delta','TextColor')
 for(const v of [-1,1]){data['PersistantTrackerPlugin.SessionBestLiveDeltaSeconds']=v;assert.equal(dc(),v>0?'#FFFF3030':green)}
 const raw=(key,v)=>data['DataCorePlugin.GameRawData.Telemetry.'+key]=v
 raw('OnPitRoad',true)
 for(const v of [null,0,false,'false']){raw('IsOnTrack',v);assert.equal(pit(),'')}
 raw('IsOnTrack',true);assert.equal(pit()[0],'F')
 data.PitLimiterOn=true;assert.equal(pit()[0],'N')
 data.SpeedKmh=101;data['IRacingExtraProperties.iRacing_PitSpeedLimitKph']=100;assert.equal(pit()[0],'O')
 raw('PlayerCarInPitStall',true);assert.ok(pit().endsWith('|STOP'))
 assert.equal(fields['Pit gear'].Bindings.Text.Formula.Expression,'[Gear]')
 data.CurrentLap=12;data.SessionTypeName='Race'
 raw('LapBestLapTime',100);raw('LapDistPct',.5)
 for(const [seconds,expected] of [[360,16],[350,15],[350.01,16],[0,12]]){
  raw('SessionTimeRemain',seconds);assert.equal(lap(),'12/~'+expected)
 }
 raw('SessionLapsTotal',20);assert.equal(lap(),'12')
 console.log(name,'timing, prediction, pit and lap rounding checks passed')
}
