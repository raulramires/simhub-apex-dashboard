const fs=require('fs'),assert=require('assert/strict'),path=require('path')
const base=process.argv[2]||path.join(__dirname,'..')
for(const name of ['Apex DT8','Apex Waykron 7']){
 const d=JSON.parse(fs.readFileSync(path.join(base,name,name+'.djson'),'utf8').replace(/^\uFEFF/,''))
 const center=d.Screens[1].Items[3],group=center.Childrens.find(i=>i.Name==='Track conditions')
 const data={},prefix='DataCorePlugin.GameRawData.Telemetry.'
 let reads=0
 function reader(field,prop='Text'){
  const i=group.Childrens.find(i=>i.Name===(field==='Surface qualifier'?field:field+' reading'))
  assert.equal(i.MinimumRefreshIntervalMS,1000)
  const fn=new Function('$prop',i.Bindings[prop].Formula.Expression)
  return ()=>fn(k=>{reads++;assert.ok(k.startsWith(prefix));return data[k.slice(prefix.length)]})
 }
 const air=reader('Air'),track=reader('Track'),wet=reader('Surface')
 assert.deepEqual([air(),track(),wet()],['—','—','—'])
 Object.assign(data,{AirTemp:20.9649,TrackTempCrew:31.6666,TrackTemp:30,TrackWetness:1})
 reads=0
 assert.deepEqual([air(),track(),wet()],['21°C','32°C','DRY'])
 assert.equal(reads,3)
 data.TrackTempCrew=null;data.AirTemp=-1.2
 assert.deepEqual([air(),track()],['-1°C','30°C'])
 data.TrackTemp=-999;data.TrackTempCrew='';data.AirTemp=0
 assert.deepEqual([air(),track()],['0°C','—'])
 const sizes=reader('Surface','FontSize')
 const qualifier=reader('Surface qualifier'),top=reader('Surface','Top')
 const labels=['—','DRY','DRY','TRACE','DAMP','WET','WET','WET']
 for(let i=0;i<labels.length;i++){
  data.TrackWetness=i;assert.equal(wet(),labels[i])
  assert.equal(qualifier(),['','','MOSTLY','','','','VERY','EXTREME'][i])
  assert.ok(top()+group.Childrens.find(x=>x.Name==='Surface reading').Height<=group.Top+group.Height)
  if(wet().length>=4)assert.ok(sizes()<=25)
 }
 for(const v of [null,8,false,undefined,'unknown']){data.TrackWetness=v;assert.equal(wet(),'—')}
 data.TrackWetness='irsdk_TrackWetness_VeryWet';assert.equal(wet(),'WET');assert.equal(qualifier(),'VERY')
 assert.deepEqual(group.Bindings.Visible,center.Childrens[0].Bindings.Visible)
 for(const item of group.Childrens){
  assert.ok(item.Left+item.Width<=center.Childrens[0].Left)
  assert.ok(item.Top+item.Height<=center.Childrens[2].Top)
 }
 console.log(name,'conditions, fallback, read count, alert visibility and bounds passed')
}
