const fs=require('fs'),assert=require('assert')
for(const name of ['Apex DT8','Apex Waykron 7']){
 const d=JSON.parse(fs.readFileSync(__dirname+'/../'+name+'/'+name+'.djson'))
 const vars=d.Variables.DashboardVariables,children=d.Screens[0].Items[1].Childrens
 const data={'Settings.DriverName':'Local','Settings.DriverNumber':'09','Settings.ApexTheme.Key':'original','Settings.DriverFlag.Key':'br',CurrentLap:1,Fuel:10,SessionTypeName:'Race',SessionLapsTotal:10,LapDistPct:0}
 const compile=f=>{let root={},fn=new Function('$prop','root',f.Expression);return ()=>fn(k=>data[k]??data[k.split('.').pop()],root)}
 const variable=n=>compile(vars.find(v=>v.VariableName===n).ValueExpression)
 const read=(item,field)=>compile(children.find(i=>i.Name===item).Bindings[field].Formula)
 const driver=read('Driver name','Text'),num=read('Race number','Text'),country=read('Driver flag','Image'),palette=variable('ApexPalette'),fuel=variable('ApexFuel')
 assert.deepStrictEqual([driver(),num(),country()],['Local','09','Flag_br'])
 const original=palette()
 assert.equal(fuel().split('|')[0],'—')
 Object.assign(data,{'ApexFuel.DriverName':'Test Name','ApexFuel.DriverNumber':'007','ApexFuel.Country':'jp','ApexFuel.Theme':'carbon','ApexFuel.Sample':'2.75|3L AVG','ApexFuel.FuelOptions':'11|1.5'})
 assert.deepStrictEqual([driver(),num(),country()],['Test Name','007','Flag_jp'])
 assert.notEqual(palette(),original)
 let out=fuel().split('|')
 assert.equal(out[0],'+19.00');assert.equal(out[4],'3L AVG');assert.equal(out[5],'1')
 data['ApexFuel.FuelOptions']='10|0'
 out=fuel().split('|');assert.equal(out[0],'+17.50');assert.equal(out[5],'0')
 data['ApexFuel.Theme']='';assert.equal(palette(),original)
 console.log(name,'shared profile, fallback, reserve and threshold passed')
}
