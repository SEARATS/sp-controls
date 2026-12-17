'use strict';
const $ = s => document.querySelector(s);
const groups = Object.keys(catalog);
const library = {Pages:['Settings','Overview'],Components:['Tab strip','Settings rows','Inventory','Meters'],Widgets:['Inputs','Selection','Actions','Palette']};
const originalPacks = structuredClone(packs);
const rows = Object.values(catalog).flat();
let saved = {}, draft = {}, advanced = false, active = 0, query = '', message = '', closed = false;
let sub = 1;
let page = 'Settings', theme = 'Vanilla';
const optional = {Alternative:'alternative.js'};
function registerTheme(name, colors) {
  originalPacks[name] = structuredClone(colors);
  packs[name] = colors;
}
function loadTheme(name) {
  if(packs[name]) return Promise.resolve();
  return new Promise((resolve,reject)=>{
    const script = el('script');
    script.src = optional[name];
    script.onload = () => packs[name] ? resolve() : reject(Error(name));
    script.onerror = () => reject(Error(name));
    document.head.append(script);
  });
}
let selection = 0;
async function switchTheme(name) {
  const request = ++selection;
  try {
    if(name==='Compare') await Promise.all(Object.keys(optional).map(loadTheme));
    else await loadTheme(name);
    if(request===selection) choose(page,name);
  } catch(error) {
    if(request===selection) $('#styles').title = 'Missing optional theme: '+error.message;
  }
}
let samples = {};
function remember(input,key,property='value',event='input'){
  if(key in samples) input[property] = samples[key];
  input.dataset.sample=key;
  input.addEventListener(event,()=>{
    samples[key]=input[property];
    for(const other of document.querySelectorAll('[data-sample]')){
      if(other.dataset.sample!==key || other===input || other[property]===samples[key]) continue;
      other[property]=samples[key];
      if(other.type==='range') other.oninput();
    }
  });
  return input;
}
const defaults = () => Object.fromEntries(rows.map(([key,value]) => [key,value]));
function reset() {
  Object.assign(packs,structuredClone(originalPacks));
  samples = {};
  saved = defaults();
  draft = {...saved};
  advanced = true; sub = 1; closed = false;
  active = 0;
  message = query = '';
  render();
}
function el(tag, text, cls) {
  const n = document.createElement(tag);
  if (text != null) n.textContent = text;
  if (cls) n.className = cls;
  return n;
}
function button(label, fn, cls) {
  const b = el('button',label,cls);
  b.onclick = fn;
  return b;
}
function markEdits() {
  const dirty = name => catalog[name].some(([key])=>draft[key]!==saved[key]);
  document.querySelectorAll('[data-pack="Alternative"] .choices button').forEach((b,i)=>{
    b.classList.toggle('edited',dirty(groups[i]));
  });
  const undo = document.querySelector('.revert');
  if(undo) undo.hidden = !dirty(groups[active]);
}
function tabs() {
  const strip = el('div',null,'strip'), list = el('div',null,'choices');
  groups.forEach((name,i) => list.append(button(name,()=>{
    active = i; query = ''; message = ''; render();
  }, active === i ? 'on' : '')));
  const shift = dx => list.scrollBy({left:dx,behavior:'smooth'});
  list.onwheel = e => {
    if(list.scrollWidth > list.clientWidth && e.deltaY) { e.preventDefault(); list.scrollLeft += e.deltaY; }
  };
  const prev = button('◀',()=>shift(-180)), next = button('▶',()=>shift(180));
  strip.append(prev,list,next);
  requestAnimationFrame(()=>{
    prev.hidden = next.hidden = list.scrollWidth <= strip.clientWidth;
    const selected = list.children[active];
    list.scrollLeft = selected.getBoundingClientRect().left - list.getBoundingClientRect().left - 25;
  });
  return strip;
}
function editor([key,value,help,opt={}], info) {
  const row = el('div',null,'row'), label = el('label',key);
  const input = el(opt.choices ? 'select' : 'input');
  input.setAttribute('aria-label',key);
  label.onclick = () => input.click();
  row.append(label);
  const change = v => {
    draft[key] = v; markEdits(); message = '';
    document.querySelectorAll('.sim [aria-label]').forEach(n=>{
      if(n.getAttribute('aria-label') === key) {
        if(n.type === 'checkbox') n.checked = v;
        else n.value = v;
      }
    });
    document.querySelectorAll('.title span').forEach(n=>n.textContent=title());
  };
  if(typeof value === 'boolean') {
    input.type = 'checkbox'; input.checked = draft[key]; input.onchange = ()=>change(input.checked);
    row.append(input);
  } else if(opt.choices) {
    opt.choices.forEach(x=>input.append(el('option',x)));
    input.value = draft[key]; input.onchange = ()=>change(input.value);
    row.append(input);
  } else {
    const {min=0,max=100,step=1,unit=''} = opt;
    Object.assign(input,{type:'number',min,max,step,value:draft[key]});
    const set = x => change(Number.isFinite(x) ? Math.max(min,Math.min(max,x)) : draft[key]);
    input.onchange = ()=>set(input.valueAsNumber);
    const area = el('div',null,'step');
    area.append(button('−',()=>set(draft[key]-step)),input,button('+',()=>set(draft[key]+step)),el('span',unit));
    row.append(area);
  }
  const undo = button('↺',()=>change(value));
  undo.title = 'Restore default';
  row.append(el('small','default: '+(typeof value==='boolean'?(value?'on':'off'):value)),undo);
  row.onmouseenter = row.onfocusin = ()=>info.textContent = key+' — '+help;
  return row;
}
function settings(box) {
  const surface = el('div',null,'surface'), info = el('div',message || 'Point to a setting to see its description.','help');
  if(page === 'Settings') box.append(tabs());
  function fill() {
    surface.replaceChildren();
    const filters = ['General','Moving and snapping','Order and look'];
    if(!query && active===0 && page==='Settings'){
      const bar=el('div',null,'subtabs');
      filters.forEach((name,i)=>bar.append(button(name,()=>{sub=i;render()},i===sub?'on':'')));
      surface.append(bar);
    }
    for(const group of query ? groups : [groups[active]]) {
      const matches = catalog[group].filter(([key,,help,opt])=>
        (query || group!=='Windows' || page!=='Settings' || (opt?.category??1)===sub) &&
        (advanced || !opt?.advanced) && (key+' '+help).toLowerCase().includes(query.trim().toLowerCase()));
      if(matches.length) surface.append(el('div',group==='Windows' && !query && page==='Settings' ? (sub===1?'Moving, sizing and snapping':filters[sub]) : group,'group'),...matches.map(row=>editor(row,info)));
    }
    if(!message && box.parentElement.dataset.pack==='Alternative'){
      const key=surface.querySelector('.row label')?.textContent;
      info.textContent=key ? key+' — '+rows.find(r=>r[0]===key)[2] : '';
    }
    if(!surface.querySelector('.row')) surface.append(el('p','No matching settings'));
  }
  const search = el('input');
  search.placeholder = 'Search…'; search.value = query;
  search.oninput = ()=>{
    query = search.value;
    document.querySelectorAll('article').forEach(a=>{ a.fill?.(); a.querySelector('footer input').value=query; });
  };
  box.parentElement.fill = fill;
  fill();
  const footer = el('footer');
  function apply() { saved = {...draft}; message = 'Applied to this demo session.'; render(); }
  footer.append(search,el('span','↺  = the default','hint'),button(advanced?'Show fewer settings':'Show all settings',()=>{advanced=!advanced;render()},'primary push'),
    button('Cancel',cancel),button('Apply',apply),button('OK',()=>{closed=true;apply()}));
  if(box.parentElement.dataset.pack==='Alternative' && page==='Settings'){
    const undo = button('↶',()=>{
      for(const [key] of catalog[groups[active]]) draft[key]=saved[key];
      message=''; render();
    },'revert');
    undo.title = 'Revert edits on this tab';
    footer.insertBefore(undo,footer.querySelector('.primary'));
  }
  box.append(surface,info,footer);
  markEdits();
}
function cancel(){draft={...saved};closed=true;message='';render()}
function title(){return (page==='Settings'?'Interface settings':page)+(rows.some(([key])=>draft[key]!==saved[key])?'  •':'')}
function sample(box) {
  const area = el('div',null,'surface');
  const line = (label,...children) => {
    const row = el('div',null,'line');
    row.append(el('label',label),...children); area.append(row);
  };
  if(page==='Tab strip') area.append(tabs(),el('h2',groups[active]));
  if(['Inventory','Overview'].includes(page)) {
    const details = el('details'); details.open = true; remember(details,'stores','open','toggle');
    const table = el('table');
    table.innerHTML = '<tr><th>Item</th><th>Available</th><th>Capacity</th></tr><tr><td>Fresh water</td><td>850</td><td>1,000</td></tr><tr><td>Provisions</td><td>72</td><td>120</td></tr>';
    details.append(el('summary','Stores · 2 items'),table); area.append(details);
  }
  if(['Meters','Overview','Inputs'].includes(page)) {
    for(const [label,v] of [['Fresh water',85],['Provisions',60]]) {
      const bar = el('progress'), slider = el('input'), output = el('output',v+'%');
      bar.max=100; bar.value=v; slider.type='range'; slider.value=v;
      slider.oninput=()=>{bar.value=slider.value;output.textContent=slider.value+'%'};
      remember(slider,label); slider.oninput();
      line(label,slider,bar,output);
    }
  }
  if(page==='Inputs'){
    line('Text entry',remember(el('input'),'text'));
    area.append(editor(rows.find(([key])=>key==='Visible at the edge'),el('div')));
    const color=el('input'); color.type='color'; color.value='#80cbba'; line('Color',remember(color,'color'));
  }
  if(page==='Selection'){
    const info = el('p','Choose a setting');
    area.append(editor(rows[0],info),editor(catalog.Desktop[0],info),info);
    for(const name of ['Primary','Secondary']){
      const radio=el('input');radio.type='radio';radio.name=box.parentElement.dataset.pack;
      radio.checked=samples.radio===name;
      radio.onchange=()=>{ samples.radio=name; document.querySelectorAll('input[type=radio]').forEach(r=>r.checked=r.value===name) };
      radio.value=name;line(name,radio);
    }
  }
  if(page==='Actions'){
    const out = el('output',samples.action??'Ready');
    line('Buttons',...['Apply','Cancel','Reset'].map((name,i)=>button(name,()=>{samples.action=name;render()},i===0?'primary':'')),out);
    const details = remember(el('details'),'actions','open','toggle');details.append(el('summary','More options'),el('p','Disclosure content'));area.append(details);
  }
  if(page==='Palette'){
    const host = box.parentElement, pack = packs[host.dataset.pack];
    const code = el('textarea');
    code.readOnly = true;
    code.setAttribute('aria-label','C# style pack');
    const exportPack = () => {
      code.value = 'new StylePack("Custom", '+Object.values(pack).map(v=>v.replace('#','0x')).join(', ')+')';
    };
    for(const [token,value] of Object.entries(pack)){
      const picker = el('input'), out = el('output',value);
      picker.setAttribute('aria-label',token);
      const size = token==='size';
      picker.type = size?'range':'color';
      if(size) {picker.min=10; picker.max=20}
      picker.value = value;
      picker.oninput = () => {
        pack[token] = out.textContent = picker.value;
        host.style.setProperty('--'+token,picker.value+(size?'px':''));
        exportPack();
      };
      line(token,picker,out);
    }
    exportPack();
    area.append(el('p','Changes follow this pack across views until reset. Copy the C# constructor to use your colors in game.'),code);
  }
  box.append(area);
}
function choose(p,t){page=p;theme=t;closed=false;message='';render()}
function render(){
  $('#view').value = page;
  $('#styles').replaceChildren(...[...new Set([...Object.keys(packs),...Object.keys(optional)]),'Compare'].map(t=>button(t,()=>switchTheme(t),theme===t?'on':'')));
  const stage=$('#stage');stage.replaceChildren();stage.className=theme==='Compare'?'compare':'';
  for(const name of theme==='Compare'?Object.keys(packs):[theme]){
    const host=el('article');host.dataset.pack=name;host.style.width=$('#width').value;
    for(const [key,value] of Object.entries(packs[name]))host.style.setProperty('--'+key,value+(key==='size'?'px':''));
    stage.append(host);if(theme==="Compare")host.append(el('div',name,'pack'));
    if(closed){host.append(button('Reopen '+page,()=>{closed=false;render()}));continue}
    const box=el('div',null,'sim'), bar=el('div',null,'title');
    host.append(box);bar.append(el('span',title()),button('×',cancel));box.append(bar);
    if(page==='Settings'||page==='Settings rows')settings(box);else sample(box);
  }
}
for(const [category,list] of Object.entries(library)){
  const options=el('optgroup'); options.label=category;
  list.forEach(p=>options.append(el('option',p)));
  $('#view').append(options);
}
$('#view').onchange=e=>choose(e.target.value,theme);
$('#width').onchange=render;
$('#reset').onclick=reset;
reset();
