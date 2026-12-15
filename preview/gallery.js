'use strict';
const $ = selector => document.querySelector(selector);
const pages = ['Inputs','Tables','Lists & trees','Meters','Layout','Native controls','Settings','Rows','Advanced','Popup'];
const slug = s => s.toLowerCase().replace(/[^a-z0-9]+/g,'-');
const params = new URLSearchParams(location.search);
const shot = params.has('shot');
const container = $('#body');
const references = $('#game');
const selected = $('#page');
const theme = $('#theme');
const mode = $('#mode');
const mix = $('#mix');
const notice = $('#notice');
let index = 0;

function row(label,widget){return '<div class="form"><span>'+label+'</span>'+widget+'</div>'}
function button(text,cls=''){return '<button class="'+cls+'">'+text+'</button>'}
function field(value){return '<input value="'+value+'">'}
function check(label,checked=false,radio=false){
  return '<label><input '+(radio?'type="radio" name="source"':'type="checkbox"')+(checked?' checked':'')+'>'+label+'</label>';
}
function slider(n,max=100){
  return '<input type="range" max="'+max+'" value="'+n+'" style="--value:'+100*n/max+'%">';
}
function progress(n){return '<progress max="100" value="'+n+'"></progress>'}
function choice(options){return '<select>'+options.map(x=>'<option>'+x+'</option>').join('')+'</select>'}
const radios='<div class="inline">'+check('Primary',true,true)+check('Secondary',false,true)+'</div>';
const step = (n,unit='')=>'<div class="stepping">'+button('−')+field(n)+button('+')+'<span>'+unit+'</span></div>';
const modePicker=choice(['Automatic','Manual','Disabled']);
function inputs(){
  return row('Mode',modePicker)+row('Amount',field(25))+row('Call sign',field('Alpha'))+
    'Notes<textarea>Enter briefing notes here.</textarea>Allocation'+slider(45)+'<output>45%</output>'+
    '<div class="inline">'+check('Show labels',true)+check('Inherit setting')+button('Hold')+'</div>'+radios+
    row('Counter',button('−')+'<span class="fill">0</span>'+button('+'))+
    row('Path',field('missions/example.ini')+button('...'))+'<hr>'+button('Sample action','wide primary')+'<div id="status">Call sign: Alpha</div>';
}
function tables(){
  return '<div class="table"><table><thead><tr>'+['Aircraft','State','Selected','Ready','Actions',''].map((v,i)=>
    '<th style="width:'+([145,125,80,155,120][i]||'auto')+'px">'+v+'</th>').join('')+'</tr></thead><tbody>'+
    [['SH-60B','Ready',100],['F-14A','Preparing',65],['A-6E','Queued',30]].map(([name,state,n])=>
    '<tr><td>'+name+'</td><td>'+state+'</td><td>'+check('')+'</td><td>'+progress(n)+'</td><td>'+button('Inspect')+'</td><td></td></tr>').join('')+
    '</tbody></table></div><div class="bottom" id="status">Select an aircraft or use Inspect.</div>';
}
function lists(){
  return '<div class="pair" style="height:100%"><div style="flex:0 0 33%"><details open><summary>Surface ships</summary><div>Cruiser<br>Destroyer<br>Frigate</div></details><details><summary>Aircraft</summary><div>Fighter<br>Helicopter</div></details></div>'+
    '<div style="padding:8px;position:relative"><div class="collection"><input placeholder="Search hulls…"></div><div class="inline">'+check('Available',true)+'</div>'+
    choice(['Cruiser','Destroyer','Frigate','Submarine'])+'<hr><div class="collection items">Alpha<br>Bravo<br>Charlie</div>'+
    '<div class="bottom">'+button('Add')+button('Remove')+'<div>Right-click the tree for its context menu.</div></div></div></div>';
}
function meters(){
  const meter=(name,n,text)=>'<div class="row"><span style="width:48px">'+name+'</span><div class="fill" style="position:relative">'+progress(n)+'<span style="position:absolute;inset:0">'+text+'</span></div></div>';
  return meter('Hangar',65,'65 / 100 t')+'<div class="row"><div class="fill">'+meter('Deck',30,'3 / 10 spots')+meter('Crew',25,'1 / 4 teams')+'</div>'+button('Complete')+'</div><hr>Segmented progress<div class="row">'+
    ['Queued','Preparing','Inspected','Ready'].map((text,i)=>'<div class="fill" style="flex:'+(i?1:2)+'">'+progress([100,100,60,0][i])+text+'</div>').join('')+
    '</div>Readiness'+slider(65)+'<div class="row">Unavailable<span class="fill">Preparing</span>Ready</div><output>65%</output><br>Indeterminate progress<hr>'+
    '<div class="pair">'+[['Speed',18,'kts','Flank','Full','Cruise','Stop'],['Depth',60,'m','Surface','Patrol','','Deep']].map(([name,n,unit,...labels])=>
      '<div class="card">'+name+'<div class="vertical">'+field(n)+unit+'<div class="row">'+slider(n,unit==='m'?180:36)+'<div>'+labels.join('<br>')+'</div></div></div></div>').join('')+'</div>';
}
function layout(){
  return '<div class="pair"><div class="card">Expand to show the field details.'+button('⌄','reveal')+'</div><div class="card"><div class="triangle"></div></div></div>'+
    '<div id="detail" hidden>Type: Escort<br>Status: Ready</div><details open><summary>Event cards</summary><div>'+
    '<div class="card">07:30:12<br><b>Contact acquired</b><br>Bearing 148°</div><div class="card">07:30:18<br><b>Formation set</b><br>Screen assigned</div></div></details>';
}
function native(){
  return '<div class="tools">Display</div><div class="tools">'+button('Focus')+button('Track')+'</div><hr>'+button('Show popup')+
    '<div class="card popup" '+(index===9?'':'hidden')+'>A native popup anchored to the button.</div><div id="status">Color: #FFBE483A</div><hr>'+
    '<div class="card"><b>Signal acquired</b> · <i>Bearing 148°</i></div><details open><summary>Color picker</summary><div><div class="swatch"></div>'+
    ['Red','Green','Blue'].map((name,i)=>'<div class="row"><span style="width:65px">'+name+'</span>'+slider([190,72,58][i],255)+'</div>').join('')+'</div></details>';
}
function rows(){
  return '<b>▼ Inventory</b><div>Expanded row details</div><hr>'+row('Step',step(10,'px'))+row('Selection',modePicker)+'<hr>'+
    '<div class="inline">'+check('Enabled',true)+check('Disabled')+check('Inherited')+button('Active','pressed')+'</div>'+radios+button('Apply','primary')+button('Cancel');
}
let group='Windows', query='';
const defaults=Object.fromEntries(Object.values(catalog).flat().map(([name,value])=>[name,value]));
let saved={...defaults},draft={...saved};
const categories = ['General','Moving and snapping','Order and look'];
let category=1;
function dirty(name){
  return catalog[name].some(([key])=>saved[key]!==draft[key]);
}
function updateEdits(){
  document.querySelectorAll('.tabbar button').forEach(tab=>tab.classList.toggle('edited',dirty(tab.textContent)));
  const undo=$('.revert');
  if(undo)undo.hidden=!dirty(group);
}
function settings(){
  const alt=theme.value==='Alternative';
  return '<div class="settings"><div class="tabbar">'+Object.keys(catalog).map(name=>button(name,name===group?'active':'')).join('')+'</div><div id="entries"></div>'+
    '<div class="bottom" style="margin:10px"><div class="card" id="help" style="height:66px"></div><div class="footer">'+'<input placeholder="Search…">'+(alt?'<span class="legend">↺ = the default</span>'+button('↶','revert')+button(index===8?'Show fewer settings':'Show all settings','more'):button('Advanced',index===8?'pressed':''))+
    button('Cancel')+button('Apply')+button('OK','ok')+'</div></div></div>';
}
function populate(){
  const entries=$('#entries');
  entries.replaceChildren();
  const alt=theme.value==='Alternative';
  $('#help').textContent='';
  if(alt&&group==='Windows'){
    const tabs=document.createElement('div');
    tabs.className='subtabs';
    for(const i of [1,0,2]) tabs.insertAdjacentHTML('beforeend',button(categories[i],category===i?'active':''));
    entries.append(tabs);
  }
  updateEdits();
  for(const name of query&&!alt?Object.keys(catalog):[group]){
    const items=catalog[name].filter(([key,,help,o])=>(!alt||group!=='Windows'||query||(o?.category??1)===category)&&(index===8||!o?.advanced)&&(key+' '+help).toLowerCase().includes(query.toLowerCase()));
    if(!items.length)continue;
    entries.insertAdjacentHTML('beforeend','<h4>'+(alt&&group==='Windows'&&!query?categories[category]:name)+'</h4>');
    for(const [key,value,help,opt={}] of items){
      const widget=typeof value==='boolean'?check('',draft[key]):opt.choices?choice(opt.choices):step(draft[key],opt.unit);
      entries.insertAdjacentHTML('beforeend',row(key,widget+'<small>'+(alt?'default: '+(typeof value==='boolean'?(value?'on':'off'):value):'Default: '+String(value).replace(/^[tf]/,s=>s.toUpperCase()))+'</small>'+button('↺')));
      const line=entries.lastChild, input=line.querySelector('input,select');
      if(opt.choices)input.value=draft[key];
      if(alt&&!$('#help').textContent)$('#help').textContent=key+' — '+help;
      line.onfocusin=line.onmouseenter=()=>$('#help').textContent=key+' — '+help;
      line.lastChild.onclick=()=>{draft[key]=value;populate()};
      input.onchange=()=>{draft[key]=input.type==='checkbox'?input.checked:opt.choices?input.value:Math.min(opt.max??100,Math.max(opt.min??0,+input.value||0));if(typeof value==='number')input.value=draft[key];updateEdits()};
      input.dataset.step=opt.step??1;
    }
  }
}
const views=[inputs,tables,lists,meters,layout,native,settings,rows,settings,native];
function render(){
  index=selected.selectedIndex;
  const current=index===8?6:index===9?5:index;
  const name=theme.value, browser=$('#browser');
  browser.className=name==='Vanilla'?'':'alt';
  for(const [key,value] of Object.entries(packs[name]))browser.style.setProperty('--'+key,value);
  $('nav').innerHTML=pages.slice(0,8).map((name,i)=>button(name,i===current?'on':'')).join('');
  container.innerHTML=views[index]();
  if($('#entries')){
    populate();
    const search=$('.footer input');
    search.value=query;
    search.oninput=()=>{query=search.value;populate()};
  }
  if(index===0||index===7)container.querySelectorAll('input[type=checkbox]')[index===0?1:2].indeterminate=true;
  container.querySelectorAll('[type=range]').forEach(range=>{
    range.oninput=()=>{
      range.style.setProperty('--value',100*range.value/range.max+'%');
      if($('.swatch'))$('.swatch').style.background='rgb('+Array.from(container.querySelectorAll('[type=range]'),x=>x.value).join(',')+')';
      if($('output'))$('output').textContent=range.value+'%';
    };
  });
  references.src='captures/'+name.toLowerCase()+'-'+slug(pages[index])+'.png';
  resize();
}
function resize(){
  const split=mode.value==='Side by side', width=split?2080:1040;
  const zoom=Number($("#zoom").value);
  const scale=shot?1541/1040:zoom?zoom*1541/(1040*devicePixelRatio):Math.max(0.1,Math.min((innerWidth-24)/width,(innerHeight-80)/760));
  $('main').style.width=width*scale+'px';
  $('main').style.height=760*scale+'px';
  $('section').style.transform='scale('+scale+')';
  container.parentElement.inert=mode.value==="Game";
  references.hidden=mode.value==='Browser';
  references.style.left=split?'1040px':'0';
  references.style.mixBlendMode=mode.value==='Difference'?'difference':'normal';
  mix.hidden=mode.value!=='Overlay';
  references.style.opacity=mix.hidden?1:mix.value/100;
  notice.textContent=!references.hidden&&!references.naturalWidth?'Load local captures to compare':split?'Browser (left)   /   Noesis (right)':'';
}
function show(i){selected.selectedIndex=i;query='';render()}
$('#browser').onclick=e=>{
  const b=e.target.closest('button');
  if(!b)return;
  const label=b.textContent;
  if(b.closest('nav'))return show(pages.indexOf(label));
  if(b.closest('.tabbar')){group=label;return show(index)}
  if(label==='Show popup')return show(index===9?5:9);
  if(b.closest('.subtabs')){category=categories.indexOf(label);query="";$(".footer input").value="";populate();return}
  if(b.classList.contains('revert')){for(const [key] of catalog[group])draft[key]=saved[key];populate();return}
  if(b.classList.contains('more')){selected.selectedIndex=index===8?6:8;return render()}
  if(label==='Advanced'){selected.selectedIndex=index===8?6:8;return render()}
  if(label==='⌄')$('#detail').hidden=!$('#detail').hidden;
  if(label==='+'||label==='−'){
    const n=b.parentNode.querySelector('input, .fill'),dir=label==='+'?1:-1;
    if(n.tagName==='INPUT'){
      n.value=Number(n.value)+dir*Number(n.dataset.step||1);
      n.dispatchEvent(new Event('change'));
    }else n.textContent=Number(n.textContent)+dir;
  }
  if(b.closest('.footer')){
    if(label==='Cancel'){draft={...saved};populate()}else saved={...draft};updateEdits();
  }
  if(label==='Complete'){container.querySelector('progress').value=100;container.querySelector('progress+span').textContent='100 / 100 t'}
  if(label==='Add')$('.items').append(document.createElement('br'),'New group');
  if(label==='Remove')$('.items').lastChild?.remove();
  if(label==='Track'||label==='Hold')b.classList.toggle('pressed');
  if($('#status'))$('#status').textContent=label==='Inspect'?b.closest('tr').firstChild.textContent:label;
};
pages.forEach(name=>selected.add(new Option(name,name)));
selected.onchange=()=>show(selected.selectedIndex);
theme.onchange=render;
$("#zoom").onchange=mode.onchange=mix.oninput=references.onload=references.onerror=window.onresize=resize;
if(shot)document.documentElement.className='shot';
if(params.has('mode')) mode.value=params.get('mode');
selected.selectedIndex=Math.max(0,pages.map(slug).indexOf(params.get('page')));
theme.selectedIndex=params.get('theme')==='alternative'?1:0;
render();
