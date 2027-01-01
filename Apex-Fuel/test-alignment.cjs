// Exercise the packaged bindings with both numeric and text gear telemetry.
const fs = require('node:fs')
const assert = require('node:assert/strict')
const screens = name => JSON.parse(fs.readFileSync(`${__dirname}/../${name}/${name}.djson`)).Screens
const load = name => screens(name)[1].Items
const bind = (item, key) => new Function('$prop', item.Bindings[key].Formula.Expression)

for (const device of ['DT8','Waykron 7']) {
  for (const family of ['Apex ', 'Apex Oval ', 'Apex Rally ']) {
    const name = family + device
    function checkText(item) {
      if (item.IsTextItem) {
        const label = name + ' / ' + item.Name
        const warning = item.Name === 'Warning symbol' && item.Text === '\u26a0'
        assert.equal(item.Font, warning ? 'Segoe UI Symbol' : 'Apex Display', label)
        if (!warning) assert.equal(item.FontWeight, 'Bold', label)
        for (const key of ['UseMonospacedText','CharWidth','SpecialCharsWidth','SpecialChars']) {
          assert.equal(item[key], undefined, label + ' / ' + key)
          assert.equal(item.Bindings?.[key], undefined, label + ' / ' + key)
        }
      }
      item.Childrens?.forEach(checkText)
    }
    for (const screen of screens(name)) screen.Items.forEach(checkText)
  }
  const wide = device === 'DT8'
  const race = load('Apex '+device).flatMap(group => group.Childrens || [])
  const rally = load('Apex Rally '+device).find(item => item.Name === 'Current gear')
  for (const [item,center] of [
    [race.find(a=>a.Name==='Selected gear'),wide?640:512],
    [race.find(a=>a.Name==='Pit gear'),wide?678:545],
    [rally,wide?640:512]
  ]) {
    assert.equal(item.Left+item.Width/2,center)
    assert.equal(item.HorizontalAlignment,1)
    assert.equal(item.Bindings.Left,undefined)
  }
  const popup=load('Apex '+device)[6].Childrens
  assert.equal(popup.length,3)
  for (const text of ['5.2%','53.2%','100.0%']) {
    const fields=Array(15).fill('').concat('1','BB',text,'#FFFF5353').join('|')
    const visible=popup.slice(1).filter(a=>bind(a,'Visible')(()=>fields))
    assert.equal(visible.length,1)
    assert.equal(bind(visible[0],'Text')(()=>fields),text)
  }
  console.log(device,'road, pit and Rally gear positions passed')
}

const oval = load('Apex Oval Waykron 7')
for (const group of oval.slice(4,6)) {
  const get = name => group.Childrens.find(a=>a.Name===name)
  const access = get('Pit access'), incidents = get('Incidents')
  assert.ok(access.Left+access.Width+4<=incidents.Left)
  const size = bind(get('Laps to go'),'FontSize')
  for (const [text,expected] of [['500',43],['~99',43],['~200',36],['~1000',28]])
    assert.equal(size(()=> '1/~501|'+text),expected)
}
const speed = oval[6].Childrens.find(a=>a.Name==='Pit speed')
assert.equal(speed.Bindings.CharWidth,undefined)
assert.ok(speed.FontSize*(4*.608+.244)<=speed.Width)
console.log('Waykron Oval green, FCY and pit clearances passed')
