(() => {
 'use strict';
 const root=document.getElementById('r95-notifications'); if(!root)return;
 const $=id=>document.getElementById('r95-'+id), d=root.dataset, panel=$('notification-panel'), bell=$('bell');
 let loading=false, again=false, high=null, socket=null, retryAt=0, handshake=false, lastFrame=0;
 const chat=!!document.getElementById('connect-app'), RS='\x1e';
 // Move overlays outside header's backdrop-filter containing block.
 document.body.append(panel,$('toasts'));
 const menu=document.getElementById('mainNavbar');
 const filters=[...panel.querySelectorAll('[data-nx991-filter]')];
 let items=[], filter='all', listSignature=null, placementFrame=0;
 function place(){
  placementFrame=0;if(panel.hidden)return;
  const vv=window.visualViewport, x=vv?.offsetLeft||0,y=vv?.offsetTop||0, width=vv?.width||document.documentElement.clientWidth,height=vv?.height||window.innerHeight;
  const r=bell.getBoundingClientRect(), edge=8, w=Math.max(0,Math.min(410,width-2*edge));
  const mid=(r.left+r.right)/2, left=Math.max(x+edge,Math.min(mid-w/2,x+width-w-edge));
  const top=Math.max(y+edge,r.bottom+10);
  panel.style.setProperty('--nx991-panel-x',`${left}px`);panel.style.setProperty('--nx991-panel-y',`${top}px`);panel.style.setProperty('--nx991-panel-w',`${w}px`);panel.style.setProperty('--nx991-panel-max',`${Math.max(0,y+height-top-edge)}px`);panel.style.setProperty('--nx991-pointer-x',`${Math.max(12,Math.min(w-12,mid-left))}px`);
 }
 function schedulePlace(){if(!panel.hidden&&!placementFrame)placementFrame=requestAnimationFrame(place);}
 addEventListener('resize',schedulePlace,{passive:true});addEventListener('scroll',schedulePlace,{passive:true});window.visualViewport?.addEventListener('resize',schedulePlace,{passive:true});window.visualViewport?.addEventListener('scroll',schedulePlace,{passive:true});
 if(window.ResizeObserver){const ro=new ResizeObserver(schedulePlace);ro.observe(bell);const h=bell.closest('.mp-header');if(h)ro.observe(h);}
 menu?.addEventListener('show.bs.collapse',()=>toggle(false));
 filters.forEach(b=>b.addEventListener('click',()=>{filter=b.dataset.nx991Filter;filters.forEach(f=>f.setAttribute('aria-pressed',String(f===b)));renderList();}));
 const el=(tag,cls,txt)=>{const e=document.createElement(tag);if(cls)e.className=cls;if(txt!==undefined)e.textContent=txt;return e;};
 const label=m=>({Interest:'Listing interest',Welcome:'Automatic welcome',Text:'New message',Photo:'Photo received',Gif:'GIF received',Offer:'Price offer received',Event:'Offer status updated',Unsent:'Message unsent'}[m.kind]||'Conversation update');
 const who=m=>m.kind==='Welcome'?'Nexora':m.other?.trim()||m.role;
 const isInterest=m=>m.kind==='Interest';
 const interestWho=m=>`${who(m)}${m.count>1?' and '+(m.count-1)+(m.count===2?' other':' others'):''}`;
 const interestText=m=>`${interestWho(m)} ${m.count===1?'is':'are'} interested in your ${m.title}.`;
 const url=m=>{const u=new URL(isInterest(m)?d.details:d.connect,location.href);u.searchParams.set('id',isInterest(m)?m.listingId:m.conversationId);return u.href;};
 function openInterest(e,m){if(!isInterest(m)||e.ctrlKey||e.metaKey||e.shiftKey||e.altKey||e.button!==0)return;const form=document.getElementById('r992-interest-open');if(!form)return;e.preventDefault();form.elements.namedItem('listingId').value=String(m.listingId);form.elements.namedItem('through').value=m.createdAt;form.requestSubmit();}
 const interestSeen=new Map(), interestPopupAt=new Map();let interestBaseline=null;
 function toggle(open){panel.hidden=!open;bell.setAttribute('aria-expanded',String(open));if(open){if(menu?.classList.contains('show')&&window.bootstrap?.Collapse){window.bootstrap.Collapse.getOrCreateInstance(menu,{toggle:false}).hide();}place();$('close').focus({preventScroll:true});refresh();}}
 bell.addEventListener('click',()=>toggle(panel.hidden));$('close').addEventListener('click',()=>{toggle(false);bell.focus();});
 document.addEventListener('pointerdown',e=>{if(!panel.hidden&&!root.contains(e.target)&&!panel.contains(e.target))toggle(false);});
 document.addEventListener('keydown',e=>{if(e.key==='Escape'&&!panel.hidden){toggle(false);bell.focus();}});
 const skins={'Gaming Laptop':'gaming','MacBook':'mac','Smartphone':'phone','Business Laptop':'business','Thin & Light Laptop':'thin','Everyday Laptop':'everyday'};
 const skin=m=>Object.prototype.hasOwnProperty.call(skins,m.category)?skins[m.category]:'general';
 const art=m=>{const img=el('img','nx-note-art');img.alt='';img.decoding='async';img.src=new URL((skin(m)==='general'?'hero':skin(m))+'.svg',new URL(d.art,location.href)).href;return img;};
 const activeTimers=new Map();
 function dismiss(t){const state=activeTimers.get(t);if(!state)return;clearTimeout(state.timer);activeTimers.delete(t);t.classList.add('nx-leave');setTimeout(()=>t.remove(),240);}
 function fillToast(a,m){a.href=url(m);a.onclick=e=>openInterest(e,m);const copy=el('span','nx-toast-copy');copy.append(el('small','nx-toast-kicker',label(m)),el('strong','',isInterest(m)?interestWho(m):who(m)),el('span','nx-toast-title',isInterest(m)?`${m.count===1?'is':'are'} interested in your ${m.title}.`:m.title||'Private conversation'),el('span','nx-toast-action',isInterest(m)?'View listing →':'Open conversation →'));a.replaceChildren(art(m),copy);}
 function toast(m){const host=$('toasts');const existing=[...host.children].find(t=>t.dataset.notificationId===String(m.id)&&!t.classList.contains('nx-leave'));if(existing)return;
 const live=[...host.children].filter(t=>!t.classList.contains('nx-leave'));if(live.length>=3)dismiss(live[0]);
 const t=el('div','r95-toast nx-toast'),a=el('a','nx-toast-link'),b=el('button','nx-toast-close','×');t.dataset.skin=skin(m);t.dataset.kind=m.kind;t.dataset.groupSignature=isInterest(m)?JSON.stringify(m):'';t.dataset.notificationId=String(m.id);fillToast(a,m);
 b.type='button';b.setAttribute('aria-label','Dismiss notification');b.addEventListener('click',()=>dismiss(t));const progress=el('span','nx-toast-progress');progress.setAttribute('aria-hidden','true');t.append(a,b,progress);host.append(t);
 const state={left:6500,started:0,timer:0};activeTimers.set(t,state);
 function resume(){if(!activeTimers.has(t)||state.timer||t.matches(':hover')||t.contains(document.activeElement))return;state.started=performance.now();state.timer=setTimeout(()=>dismiss(t),state.left);t.classList.remove('nx-paused');}
 function pause(){if(state.timer){clearTimeout(state.timer);state.timer=0;state.left=Math.max(0,state.left-(performance.now()-state.started));}t.classList.add('nx-paused');}
 t.addEventListener('pointerenter',pause);t.addEventListener('pointerleave',resume);t.addEventListener('focusin',pause);t.addEventListener('focusout',()=>setTimeout(resume,0));if(t.matches(':hover')||t.contains(document.activeElement))pause();else resume();
 }
 function renderList(){
  const visible=items.filter(m=>filter==='all'||(filter==='unread'&&!m.read)||(filter==='interest'&&isInterest(m))||(filter==='message'&&!isInterest(m)));
  const sig=JSON.stringify([filter,visible]);if(sig===listSignature)return;listSignature=sig;
  const list=$('notification-list'), prev=list.scrollTop, focused=list.contains(document.activeElement)?document.activeElement.dataset.noteId:null;
  list.replaceChildren();for(const m of visible){const a=el('a','r95-note'+(m.read?'':' unread'));a.href=url(m);a.addEventListener('click',e=>openInterest(e,m));a.dataset.skin=skin(m);a.dataset.noteId=String(m.id);const icon=art(m);const body=el('span','r95-note-copy');if(isInterest(m)){body.append(el('strong','',interestText(m)),el('small','nx-interest-count',`${m.count} interested ${m.count===1?'user':'users'}`),el('small','',new Date(m.createdAt).toLocaleString()));}else body.append(el('strong','',`${label(m)} · ${who(m)}`),el('small','',m.title||'Private conversation'),el('small','',new Date(m.createdAt).toLocaleString()));a.append(icon,body);list.append(a);}if(!visible.length)list.append(el('p','r95-note-empty',filter==='unread'?'No unread notifications.':filter==='interest'?'No listing interests yet.':filter==='message'?'No message updates yet.':'Messages, offers and interests will appear here.'));
  list.scrollTop=prev;if(focused){const a=[...list.children].find(n=>n.dataset.noteId===focused);(a||list).focus({preventScroll:true});}
 }
 function render(data){const prefs=data.preferences||{};for(const t of [...$('toasts').children]){if(t.dataset.kind==='Interest'?prefs.muteInterestPopups:prefs.muteMessagePopups)dismiss(t);}const count=Number(data.unread)||0, badge=$('badge');badge.hidden=!count;badge.textContent=count>99?'99+':String(count);bell.setAttribute('aria-label',`Notifications, ${count} unread`);$('notification-status').textContent=count?`${count} unread notifications`:'You’re all caught up';
 const messages=data.items||[], interests=data.interests||[];items=[...messages,...interests].sort((a,b)=>Date.parse(b.createdAt)-Date.parse(a.createdAt));for(const m of messages){if(m.kind==='Unsent'){for(const t of $('toasts').children){if(t.dataset.notificationId===String(m.id))dismiss(t);}}}for(const t of [...$('toasts').children]){if(messages.some(m=>String(m.id)===t.dataset.notificationId&&m.muted))dismiss(t);}const newest=messages.reduce((n,m)=>Math.max(n,Number(m.id)),0);
 if(high!==null&&!prefs.muteMessagePopups){const fresh=messages.filter(m=>Number(m.id)>high&&!m.read&&!m.muted&&m.kind!=='Unsent');for(const m of fresh.slice(0,3).reverse()){if(!(chat&&Number(new URL(location.href).searchParams.get('id'))===Number(m.conversationId)&&document.hasFocus()&&document.getElementById('r9-feed')?.getClientRects().length))toast(m);}}
 high=Math.max(high||0,newest);
 const current=new Map(interests.map(m=>[String(m.id),m]));
 for(const t of [...$('toasts').children]){if(t.dataset.kind!=='Interest')continue;const m=current.get(t.dataset.notificationId);if(!m||m.read)dismiss(t);else if(!t.classList.contains('nx-leave')){const sig=JSON.stringify(m);if(t.dataset.groupSignature!==sig){t.dataset.groupSignature=sig;fillToast(t.querySelector('.nx-toast-link'),m);}}}
 for(const m of interests.slice().reverse()){
   const stamp=m.createdAt; const prior=interestSeen.get(m.id);
   // ISO UTC strings preserve database microseconds; initial history does not produce a toast storm.
   if(!prefs.muteInterestPopups&&interestBaseline!==null&&!m.read&&stamp>(prior||interestBaseline))toast(m);
   if(!prior||stamp>prior)interestSeen.set(m.id,stamp);
 }
 if(interestBaseline===null)interestBaseline=interests.reduce((max,m)=>m.createdAt>max?m.createdAt:max,'');
 renderList();}
 async function refresh(){if(loading){again=true;return;}loading=true;try{const r=await fetch(d.endpoint,{credentials:'same-origin',cache:'no-store'});if(!r.ok||r.redirected)throw Error('Unavailable');render(await r.json());}catch{$('notification-status').textContent='Notifications unavailable. Retrying…';}finally{loading=false;if(again){again=false;refresh();}}}
 // Reuse the Connect page's events; other pages maintain an authenticated notification-only socket.
 function connect(){if(chat||Date.now()<retryAt||socket?.readyState===0||socket?.readyState===1)return;retryAt=Date.now()+10000;try{const u=new URL(d.hub,location.href);u.protocol=u.protocol==='https:'?'wss:':'ws:';const s=new WebSocket(u);socket=s;handshake=false;let buffer='';lastFrame=Date.now();s.onopen=()=>s.send(JSON.stringify({protocol:'json',version:1})+RS);s.onmessage=e=>{if(socket!==s)return;lastFrame=Date.now();buffer+=e.data;const parts=buffer.split(RS);buffer=parts.pop();try{for(const part of parts){if(!part)continue;const m=JSON.parse(part);if(!handshake){if(m.error)throw Error(m.error);handshake=true;refresh();continue;}if(m.type===1&&m.target==='ConnectChanged')refresh();if(m.type===7)s.close();}}catch{s.close();}};s.onclose=()=>{if(socket===s){handshake=false;retryAt=Date.now()+10000;}};s.onerror=()=>s.close();}catch{handshake=false;}}
 window.addEventListener('marketplace:connect-changed',refresh);window.addEventListener('focus',refresh);document.addEventListener('visibilitychange',()=>{if(!document.hidden)refresh();});window.addEventListener('pagehide',()=>socket?.close());
 refresh();connect();setInterval(()=>{if(!chat&&socket&&(socket.readyState===0||socket.readyState===1)&&Date.now()-lastFrame>35000)socket.close();connect();if(chat||!handshake)refresh();},5000);setInterval(()=>{if(handshake&&socket?.readyState===1)socket.send(JSON.stringify({type:6})+RS);},12000);setInterval(refresh,25000);
})();
