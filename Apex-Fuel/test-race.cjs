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
 const bc=field('Best lap time','TextColor')
 const prefix='DataCorePlugin.GameRawData.SessionData.SessionInfo.Sessions02.'
 raw('SessionNum',1);raw('PlayerCarIdx',0)
 data[prefix+'SessionNum']='1'
 data[prefix+'ResultsPositions01.CarIdx']='0'
 data[prefix+'ResultsPositions01.FastestTime']='100.5000'
 data[prefix+'ResultsPositions02.CarIdx']='12'
 data[prefix+'ResultsPositions02.FastestTime']='101.0000'
 const now=Date.now
 let clock=100000
 Date.now=()=>clock
 try {
  data.BestLapTime=data.LastLapTime=0;update()
  data.BestLapTime=data.LastLapTime=100.5;update()
  assert.deepEqual([bc(),lc(),pc()],['#FFCB70FF','#FFCB70FF',neutral])
  data.LastLapTime=101;update()
  assert.deepEqual([bc(),lc()],[ '#FFCB70FF',yellow ])
  assert.equal(reads[prefix+'ResultsPositions01.FastestTime'],1)
  data[prefix+'ResultsPositions02.FastestTime']='100.4999'
  clock+=1000;update();assert.equal(bc(),neutral)
  data[prefix+'ResultsPositions02.FastestTime']='101'
  raw('PlayerCarIdx',12);clock+=1000;update();assert.equal(bc(),neutral)
  raw('PlayerCarIdx',0);raw('SessionNum',2);clock+=1000;update();assert.equal(bc(),neutral)
 }finally{Date.now=now}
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
 const delta=field('Live session delta'), tint=field('Live session delta','TextColor')
 for(const x of [null,undefined,'',' ',false,Infinity,'bad',9999,'9999',0,0.3,-0.25]){
  data['PersistantTrackerPlugin.SessionBestLiveDeltaSeconds']=x
  const valid=Number.isFinite(x)&&x!==9999
  assert.equal(delta(),valid?(x>0?'+':'')+x.toFixed(3):'\u2014')
  assert.equal(tint(),valid?(x>0?'#FFFF3030':'#FF00FF66'):'#FF8A9BAA')
 }
 const controls=variable('ApexControls'), tc=field('TC value','TextColor')
 const refresh=()=>data['variable.ApexControls']=controls()
 const alt=field('TC2 or alternate value'), altColor=field('TC2 or alternate value','TextColor')
 const fit=name.includes('Waykron')?field('TC2 or alternate value','FontSize'):null
 raw('dcTractionControl',null);refresh()
 assert.equal(tc(),'#FF8A9BAA');assert.equal(altColor(),'#FF8A9BAA')
 raw('dcTractionControl',0);raw('dcFuelMixture',100.25);refresh()
 assert.equal(tc(),'#FF469AFF');assert.equal(alt(),'100.25');assert.equal(altColor(),'#FFFF9B45')
 if(fit)assert.ok(fit()*(5*.608+.244)<=172)
 raw('dcTractionControl2',0);refresh()
 assert.equal(alt(),'0');assert.equal(altColor(),'#FF45E4FF')
 if(fit)assert.equal(fit(),60)
 console.log(name,'timing, prediction, pit and lap rounding checks passed')
}
