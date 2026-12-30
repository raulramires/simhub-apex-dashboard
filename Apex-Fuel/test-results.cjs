const fs=require('fs'),assert=require('assert/strict'),path=require('path')
for(const name of ['Apex DT8','Apex Waykron 7']){
 const file=path.join(process.argv[2]||path.join(__dirname,'..'),name,name+'.djson')
 const d=JSON.parse(fs.readFileSync(file,'utf8').replace(/^\uFEFF/,''))
 const idle=d.Screens[0].Items,group=idle.find(i=>i.Name==='Last race')
 const get=n=>group.Childrens.find(i=>i.Name==='Result '+n+' value')
 const props={},run=(i,k)=>{
  const root={},fn=new Function('$prop','root',i.Bindings[k].Formula.Expression)
  return ()=>fn(key=>props[key],root)
 }
 const visible=run(group,'Visible'),waiting=run(idle.find(i=>i.Name==='Telemetry status'),'Visible')
 const finish=run(get('Finish'),'TextColor'),track=run(get('Track'),'Text')
 assert.ok(!visible()&&waiting())
 props['variable.ApexGear']='#FF54E2FF'
 for(const [text,color] of Object.entries({P1:'#FFFFD447',P2:'#FFC9D3DF',P3:'#FFE49656',P4:'#FF54E2FF',DNF:'#FFFF3030'})){
  props['ApexFuel.LastRaceFinish']=text
  assert.ok(visible()&&!waiting())
  assert.equal(finish(),color)
 }
 props['ApexFuel.LastRaceTrack']='Spa-Francorchamps'
 assert.equal(track(),'Spa-Francorchamps')
 props['ApexFuel.LastRaceTrack']='Circuit de Spa-Francorchamps - Grand Prix'
 assert.ok(track().endsWith('…'))
 const bottom=group.Top+group.Height
 assert.equal(bottom,d.BaseHeight)
 for(let i of group.Childrens){
  assert.ok(i.Top>=group.Top&&i.Top+i.Height<=bottom&&i.Left>=0&&i.Left+i.Width<=d.BaseWidth)
 }
 assert.equal(group.Childrens.length,10)
 assert.ok(!JSON.stringify(d.Screens[1]).includes('LastRace'))
 console.log(name,'last race visibility, colors, layout, long name and race isolation passed')
}
