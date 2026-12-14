/* Capture returns the actual frozen preview pixels plus a readable state label. */
function installPreviewNotes({button, capture, resume, key}) {
  const dlg = document.createElement('dialog');
  dlg.className = 'preview-notes';
  dlg.dir = 'rtl';
  dlg.setAttribute('aria-label','یادداشت‌های تصویری');
  dlg.innerHTML = `<div class="pn-head"><strong>ثبت ایراد تصویری</strong><button data-role="close">بازگشت به نمایش</button></div>
    <div class="pn-body"><div class="pn-view"><svg aria-label="روی تصویر خط بکشید یا برای نشانه ضربه بزنید"></svg></div>
    <aside><label>تصویر<select data-role="frames"></select></label>
    <small>دور ناحیه خط بکش یا برای گذاشتن نشانه یک‌بار بزن.</small>
    <label>ناحیه<select data-role="marks"></select></label>
    <label>توضیح ایراد<textarea rows="3" data-role="note" placeholder="ایراد این ناحیه چیست؟"></textarea></label>
    <button data-role="remove">حذف این نشانه</button>
    <button class="pn-export" data-role="export">دریافت گزارش برای ارسال</button>
    <small data-role="status" role="status"></small></aside></div>`;
  document.body.append(dlg);
  const el = name => dlg.querySelector('[data-role="'+name+'"]');
  const svg = dlg.querySelector('svg'), ns='http://www.w3.org/2000/svg';
  const make = (tag,attrs) => {
    const node=document.createElementNS(ns,tag);
    for(const [k,v] of Object.entries(attrs)) node.setAttribute(k,v);
    return node;
  };
  const fa=n=>n.toLocaleString('fa-IR');
  const frames=new Map();
  let frame,selected,gesture,db,opening=false;
  dlg.querySelector('.pn-head').insertAdjacentHTML('beforeend',`<select data-role="tool" aria-label="ابزار"><option value="pen">قلم آزاد</option><option value="point">نقطه</option><option value="line">خط</option><option value="arrow">فلش</option><option value="ellipse">دایره و بیضی</option><option value="rect">مستطیل</option><option value="erase">پاک‌کن</option></select>
  <input aria-label="رنگ" type="color" data-role="color" value="#ffbb48"><input aria-label="ضخامت" type="range" min="1" max="14" value="3" data-role="size">
  <button data-role="undo">واگرد</button><button data-role="redo">ازنو</button><label>بزرگ‌نمایی <input type="range" min="100" max="400" value="100" data-role="zoom"></label>`);
  const undo=[],redo=[];
  const remember=()=>{undo.push(structuredClone(frame.marks));redo.length=0};
  function move(from,to){if(!from.length)return;to.push(structuredClone(frame.marks));frame.marks=from.pop();selected=frame.marks.at(-1);redraw();save()}
  el('undo').onclick=()=>move(undo,redo);el('redo').onclick=()=>move(redo,undo);
  el('zoom').oninput=()=>{let v=+el('zoom').value;svg.style.width=v+'%';svg.style.height=v*.63+'dvh'};
  const status=text=>el('status').textContent=text;
  const ready=new Promise(resolve=>{
    try {
      const request=indexedDB.open('local-preview-notes',1);
      request.onupgradeneeded=()=>request.result.createObjectStore('frames',{keyPath:'id'}).createIndex('preview','key');
      request.onsuccess=()=>{
        db=request.result;
        const read=db.transaction('frames').objectStore('frames').index('preview').getAll(key);
        read.onsuccess=()=>{read.result.sort((a,b)=>a.created-b.created).forEach(f=>frames.set(f.id,f));resolve()};
        read.onerror=()=>{db=null;resolve()};
      };
      request.onerror=()=>resolve();
    }catch{resolve()}
  });
  function save(){
    if(!db){status('ذخیرهٔ محلی در دسترس نیست. گزارش را دریافت کن.');return}
    try{
      const tx=db.transaction('frames','readwrite'),store=tx.objectStore('frames');
      if(frame.marks.length)store.put(frame);else store.delete(frame.id);
      tx.oncomplete=()=>status('تغییرات در این مرورگر ذخیره شد.');
      tx.onabort=()=>status('ذخیره انجام نشد. گزارش را دریافت کن.');
    }catch{status('ذخیره انجام نشد. گزارش را دریافت کن.')}
  }
  function ink(mark,width,current=false){
    const g=make('g',{}),points=mark.points.map(p=>p.join(',')).join(' ');
    const [x,y]=mark.points[0],color=mark.color||'#36f4da';
    g.dataset.number=mark.number;
    const unit=width/960;
    if(mark.points.length>1){
      const [u,v]=mark.points.at(-1),a=Math.atan2(v-y,u-x),l=18*unit;
      const attr={stroke:color,fill:'none','stroke-width':(mark.size||3)*unit,'stroke-linejoin':'round','stroke-linecap':'round'};
      if(mark.tool==='rect')g.append(make('rect',{...attr,x:Math.min(x,u),y:Math.min(y,v),width:Math.abs(u-x),height:Math.abs(v-y)}));
      else if(mark.tool==='ellipse')g.append(make('ellipse',{...attr,cx:(x+u)/2,cy:(y+v)/2,rx:Math.abs(u-x)/2,ry:Math.abs(v-y)/2}));
      else if(mark.tool!=='point'){
        g.append(make('polyline',{...attr,points:['line','arrow'].includes(mark.tool)?[x,y]+' '+[u,v]:points}));
        if(mark.tool==='arrow')for(const t of [a-.5,a+.5])g.append(make('line',{...attr,x1:u,y1:v,x2:u-l*Math.cos(t),y2:v-l*Math.sin(t)}));
      }
    }
    g.append(make('circle',{cx:x,cy:y,r:10*unit,fill:'#172328',stroke:color,'stroke-width':2*unit}));
    const number=make('text',{x,y:y+4*unit,fill:'white','font-size':13*unit,'font-family':'Tahoma,sans-serif','text-anchor':'middle'});
    number.textContent=fa(mark.number);g.append(number);return g;
  }
  function picture(f){
    const g=make('svg',{xmlns:ns,viewBox:`0 0 ${f.width} ${f.height}`});
    g.append(make('rect',{width:'100%',height:'100%',fill:'#182127'}),make('image',{href:f.image,width:f.width,height:f.height}));
    for(const m of f.marks)g.append(ink(m,f.width,dlg.open&&f===frame&&m===selected));
    return g;
  }
  function redraw(){
    const pic=picture(frame);
    svg.setAttribute('viewBox',pic.getAttribute('viewBox'));svg.replaceChildren(...pic.childNodes);
    el('frames').replaceChildren(...Array.from(frames.values(),(f,i)=>new Option(fa(i+1)+' · '+f.label,f.id)));
    el('frames').value=frame.id;
    el('marks').replaceChildren(...frame.marks.map(m=>new Option('ناحیهٔ '+fa(m.number)+(m.note?' · '+m.note.slice(0,25):''),String(m.number))));
    if(selected)el('marks').value=String(selected.number);
    el('note').disabled=el('remove').disabled=!selected;
    el('note').value=selected?.note||'';
    el('export').disabled=![...frames.values()].some(f=>f.marks.length);
  }
  button.addEventListener('click',async()=>{
    if(opening||dlg.open)return;opening=true;
    try{
      const snap=await capture();await ready;
      frame={...snap,key,id:crypto.randomUUID(),created:Date.now(),next:1,marks:[]};
      frames.set(frame.id,frame);selected=null;undo.length=redo.length=0;dlg.showModal();redraw();
      status(db?'':'ذخیرهٔ محلی در دسترس نیست. گزارش را دریافت کن.');
    }catch{resume();alert('گرفتن تصویر ممکن نشد. دوباره امتحان کن.')}
    finally{opening=false}
  });
  const clearGesture=()=>{if(gesture){gesture.line.remove();gesture=null}};
  function point(e){
    const p=new DOMPoint(e.clientX,e.clientY).matrixTransform(svg.getScreenCTM().inverse());
    return [Math.round(p.x),Math.round(p.y)];
  }
  svg.onpointerdown=e=>{
    if(gesture||e.button!==0)return;
    if(el('tool').value==='erase'){
      const hit=e.target.closest('g[data-number]');if(!hit)return;
      selected=frame.marks.find(m=>m.number===+hit.dataset.number);if(selected)el('remove').onclick();return
    }
    const p=point(e);if(p[0]<0||p[0]>frame.width||p[1]<0||p[1]>frame.height)return;
    const line=make('polyline',{points:p.join(','),fill:'none',stroke:'#ffcd59','stroke-width':3*frame.width/960,'stroke-linecap':'round','stroke-linejoin':'round'});
    svg.append(line);gesture={id:e.pointerId,points:[p],line};svg.setPointerCapture(e.pointerId);
  };
  function extend(e){
    if(gesture?.id!==e.pointerId)return;
    const p=point(e);p[0]=Math.min(frame.width,Math.max(0,p[0]));p[1]=Math.min(frame.height,Math.max(0,p[1]));
    const last=gesture.points.at(-1);
    if(Math.hypot(last[0]-p[0],last[1]-p[1])<frame.width/700)return;
    gesture.points.push(p);gesture.line.points.appendItem(Object.assign(svg.createSVGPoint(),{x:p[0],y:p[1]}));
  }
  svg.onpointermove=extend;
  svg.onpointerup=e=>{
    if(gesture?.id!==e.pointerId)return;
    extend(e);remember();selected={number:frame.next++,points:gesture.points,note:'',tool:el('tool').value,color:el('color').value,size:+el('size').value};
    frame.marks.push(selected);clearGesture();redraw();save();el('note').focus();
  };
  svg.onlostpointercapture=svg.onpointercancel=clearGesture;
  el('frames').onchange=()=>{clearGesture();undo.length=redo.length=0;frame=frames.get(el('frames').value);selected=frame.marks.at(-1);redraw()};
  el('marks').onchange=()=>{selected=frame.marks.find(m=>m.number===Number(el('marks').value));redraw()};
  el('note').oninput=()=>{if(selected){selected.note=el('note').value;el('marks').selectedOptions[0].textContent='ناحیهٔ '+fa(selected.number)+' · '+selected.note.slice(0,25);save()}};
  el('remove').onclick=()=>{remember();frame.marks=frame.marks.filter(m=>m!==selected);selected=frame.marks.at(-1);redraw();save()};
  el('close').onclick=()=>dlg.close();
  dlg.onclose=()=>{clearGesture();for(const [id,f] of frames)if(!f.marks.length)frames.delete(id);resume();button.focus()};
  el('export').onclick=()=>{
    const doc=document.implementation.createHTMLDocument('گزارش ایرادهای تصویری');
    doc.documentElement.lang='fa';doc.documentElement.dir='rtl';
    const meta=doc.createElement('meta');meta.setAttribute('charset','utf-8');doc.head.prepend(meta);
    const style=doc.createElement('style');style.textContent='body{font:16px/1.7 Tahoma,sans-serif;max-width:1100px;margin:auto;padding:16px;background:#161e24;color:#fff}svg{width:100%;height:auto}p{white-space:pre-wrap;overflow-wrap:anywhere}section{break-inside:avoid}';doc.head.append(style);
    const title=doc.createElement('h1');title.textContent=document.title;doc.body.append(title);
    for(const [i,f] of Array.from(frames.values()).entries()){
      if(!f.marks.length)continue;
      const section=doc.createElement('section'),h=doc.createElement('h2');
      h.textContent='تصویر '+fa(i+1)+' · '+f.label;section.append(h,picture(f));
      for(const m of f.marks){const line=doc.createElement('p');line.textContent='ناحیهٔ '+fa(m.number)+' — '+(m.note||'بدون توضیح');section.append(line)}
      doc.body.append(section);
    }
    const url=URL.createObjectURL(new Blob(['<!doctype html>',doc.documentElement.outerHTML],{type:'text/html;charset=utf-8'}));
    const a=document.createElement('a');a.href=url;a.download='preview-issues-'+Date.now()+'.html';a.click();setTimeout(()=>URL.revokeObjectURL(url),30000);
  };
}
