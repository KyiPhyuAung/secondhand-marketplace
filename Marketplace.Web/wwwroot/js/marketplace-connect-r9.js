(() => {
  'use strict';
  const app = document.getElementById('connect-app'); if (!app) return;
  const $ = id => document.getElementById('r9-' + id), d = app.dataset;
  let attachment=null, previewUrl=null;
  const token = app.querySelector('input[name="__RequestVerificationToken"]').value;
  let selected = Number(d.selected) || null, rows = [], thread = null, older = [], busy = false, refreshing = false, again = false, generation = 0, lastSignature = '', live = false, ws, lastFrame = 0, retryAt = 0, offerFocus = d.openOffer === 'true';
  let focusNext = !!selected && !offerFocus, ownSend = false, dealSignature = '', deviceSignature = '';
  const isMouse = () => matchMedia('(hover:hover) and (pointer:fine)').matches;
  function panel(name) {
    app.dataset.nx98Panel=name;
    for(const tab of app.querySelectorAll('[data-nx98-panel]')) tab.setAttribute('aria-pressed',String(tab.dataset.nx98Panel===name));
  }
  function focusComposer(){ if(isMouse() && !document.hidden) $('body').focus({preventScroll:true}); }
  for(const tab of app.querySelectorAll('[data-nx98-panel]')) tab.addEventListener('click',()=>{panel(tab.dataset.nx98Panel);if(tab.dataset.nx98Panel==='chat' && thread){focusComposer();refresh();}});
  panel(offerFocus?'deal':selected?'chat':'inbox');
  function viewport(){ const v=window.visualViewport; const h=Math.round(v?v.height:innerHeight);document.body.style.setProperty('--nx98-chat-vh',`${h}px`);document.body.classList.toggle('nx98-short-chat',h<600);document.body.classList.toggle('nx98-tiny-chat',h<360); }
  viewport();window.addEventListener('resize',viewport);window.visualViewport?.addEventListener('resize',viewport);
  const money = n => Number(n).toLocaleString('en-US') + ' MMK';
  const el = (tag, cls, text) => { const x = document.createElement(tag); if (cls) x.className = cls; if (text !== undefined) x.textContent = text; return x; };
  const button = (text, fn, primary = false) => { const b = el('button', primary ? 'r9-primary' : 'r9-secondary', text); b.type = 'button'; b.addEventListener('click', fn); return b; };
  function error(message = '') { $('error').hidden = !message; $('error').textContent = message; }
  async function request(url, options = {}) {
    const r = await fetch(url, { credentials: 'same-origin', cache: 'no-store', ...options });
    if (r.redirected || r.status === 401) throw new Error('Your session has expired. Sign in again.');
    if (!r.ok) { const body = await r.text(); throw new Error(r.status === 403 ? 'You do not have permission for this action.' : (body.length < 220 && !body.includes('<') ? body : `Request failed (${r.status}).`)); }
    return r;
  }
  const get = async (url, params = {}) => { const u = new URL(url, location.href); for (const [k,v] of Object.entries(params)) u.searchParams.set(k,v); return (await request(u)).json(); };
  const post = (url, values) => request(url, { method:'POST', headers:{'RequestVerificationToken':token,'Content-Type':'application/x-www-form-urlencoded'}, body:new URLSearchParams(values) });
  function inbox() {
    const q = $('search').value.trim().toLowerCase(), out = $('inbox'); out.replaceChildren();
    $('unread').textContent = rows.reduce((s,x)=>s+x.unread,0) + ' unread';
    for (const r of rows.filter(x=>`${x.other} ${x.title} ${x.role}`.toLowerCase().includes(q))) {
      const b = el('button','r9-thread'+(r.id===selected?' active':'')); b.type='button'; b.setAttribute('aria-pressed',String(r.id===selected));
      b.append(el('span','r9-avatar',r.other.slice(0,1).toUpperCase()));
      const labels=el('span','r9-thread-label'); labels.append(el('strong','',r.other+(r.muted?' · Muted':'')),el('small','',r.title),el('small','r9-role',r.role)); b.append(labels);
      if(r.unread) b.append(el('span','r9-badge',String(r.unread))); b.addEventListener('click',()=>select(r.id)); out.append(b);
    }
    if (!out.children.length) out.append(el('p','r9-empty',q?'No matching conversations.':'No conversations yet.'));
  }
  function select(id) { if (id===selected && thread) {panel('chat');focusComposer();return;} stopTyping(); clearRemoteTyping(); closeEmoji(); closeGif(); clearPhoto(); $('contact').hidden=true; $('peer-profile').hidden=true; $('options').hidden=true; selected=id; panel('chat');focusNext=true;dealSignature='';deviceSignature='';resetDevice();ownSend=false;offerFocus=false;generation++; thread=null; older=[]; lastSignature=''; $('body').value=''; caret=[0,0]; $('amount').value=''; $('feed').replaceChildren(el('p','r9-empty','Loading conversation…')); $('send-form').hidden=true; $('offer-form').hidden=true; $('offer-area').replaceChildren(); $('other').textContent='Loading…'; $('title').textContent=''; $('price').textContent='—'; $('listing').hidden=true; error(); const u=new URL(location.href); u.searchParams.set('id',id); u.searchParams.delete('offer'); history.replaceState(null,'',u); inbox(); refresh(); }
  function drawFeed(t) {
    const feed=$('feed'), all=[...older,...t.messages], unique=[...new Map(all.map(m=>[m.id,m])).values()].sort((a,b)=>a.id-b.id);
    const signature=JSON.stringify(unique); if(signature===lastSignature) return; const first=!lastSignature, near=feed.scrollHeight-feed.scrollTop-feed.clientHeight<100, oldHeight=feed.scrollHeight; lastSignature=signature; feed.replaceChildren();
    if ((older.length ? older[0]._more : t.more) && unique.length) feed.append(button('Load older messages',async()=>{const id=selected; try{const p=await get(d.thread,{id,before:unique[0].id}); if(id!==selected)return; if(p.messages.length){p.messages[0]._more=p.more; older=[...p.messages,...older]; lastSignature=''; drawFeed(thread); feed.scrollTop=feed.scrollHeight-oldHeight;}}catch(e){error(e.message);}}));
    if (!unique.length) feed.append(el('p','r9-empty',t.direct?'Say hello to your friend.':'Say hello, ask about the device, or make an offer.'));
    for(const m of unique) {
      const bubble=el('article','r9-bubble '+(m.mine?'mine':'theirs')+(['Event','Unsent','Welcome'].includes(m.kind)?' event':''));
      if(m.kind==='Welcome'){bubble.classList.add('nx98-welcome');bubble.append(el('small','r9-eyebrow','NEXORA · AUTOMATED WELCOME'),el('p','',m.body),el('small','', 'Automatic platform greeting — not a personal seller reply.'));}else if(m.kind==='Offer'){bubble.append(el('small','r9-eyebrow',m.mine?'YOUR OFFER':'RECEIVED OFFER'),el('strong','r9-offer-price',money(m.amount)),el('span','r9-state',m.offerState));} else if(m.kind==='Unsent'){bubble.classList.add('r95-unsent');bubble.append(el('p','',m.mine?'You unsent a message':`${t.other}${t.direct?'':` (${t.role==='Buying'?'Seller':'Buyer'})`} unsent a message`));} else {if(m.kind==='Photo'&&m.photoUrl){const link=el('a','r95-photo-link'),img=el('img','r95-chat-photo');link.href=m.photoUrl;link.target='_blank';link.rel='noopener noreferrer';img.src=m.photoUrl;img.alt='Shared media';img.loading='lazy';link.append(img);bubble.append(link);} if(m.kind==='Gif'){bubble.append(el('p','nx995-legacy-gif','GIF from previous version · media unavailable locally'));}else if(m.body)bubble.append(el('p','',m.body));if(m.mine&&['Text','Photo','Gif'].includes(m.kind)){const b=button('Unsend',()=>{if(confirm('Unsend this message for both people? They may already have seen or saved it.'))mutate(d.unsend,{messageId:m.id});});b.className='r95-unsend';bubble.append(b);}}
      const time=new Date(m.createdAt).toLocaleString([], {month:'short',day:'numeric',hour:'numeric',minute:'2-digit'}); bubble.append(el('small','r9-time',time+(m.mine&&m.kind!=='Welcome'?' · '+(m.read?'Read':'Sent'):''))); feed.append(bubble);
    }
    if(first||near||ownSend) {feed.scrollTop=feed.scrollHeight;ownSend=false;}
  }
  function resetDevice(){
    $('device-card').hidden=true;$('device-empty').hidden=false;$('device-empty').textContent='Select a listing conversation.';
    $('status-control').hidden=true;$('device-feedback').hidden=true;$('device-feedback').textContent='';$('device-photo').hidden=true;$('device-photo').removeAttribute('src');
    $('device-placeholder').hidden=false;app.dataset.direct='false';
  }
  $('device-photo').addEventListener('error',()=>{$('device-photo').hidden=true;$('device-placeholder').hidden=false;});
  function drawDevice(t){
    const sig=JSON.stringify([t.id,t.direct,t.listingId,t.listingCard,t.listingStatus,t.canManageListing,t.price]);
    if(sig===deviceSignature)return;deviceSignature=sig;
    const card=t.listingCard;
    if(t.direct||!card||!t.listingId){
      resetDevice();app.dataset.direct=String(!!t.direct);
      $('device-empty').textContent=t.direct?'Direct conversation · no listing attached.':'Listing is no longer visible.';
      return;
    }
    $('device-card').hidden=false;$('device-empty').hidden=true;
    $('device-category').textContent=card.category||'DEVICE';
    $('device-title').textContent=card.title||t.title;
    $('device-spec').textContent=[card.brand,card.model,card.condition].filter(Boolean).join(' · ');
    $('device-status').textContent=t.listingStatus==='Sold'?'Sold out':t.listingStatus||'Unavailable';
    $('device-status').dataset.saleStatus=t.listingStatus||'';
    const image=$('device-photo');let photo=null;
    try{if(card.photo){const url=new URL(card.photo,location.href);if(url.origin===location.origin&&url.pathname.toLowerCase().startsWith('/uploads/'))photo=url.href;}}catch{}
    if(photo){if(image.src!==photo){image.src=photo;image.hidden=false;$('device-placeholder').hidden=true;}}
    else {image.removeAttribute('src');image.hidden=true;$('device-placeholder').hidden=false;}
    $('price').textContent=t.price==null?'—':money(t.price);
    const link=new URL(d.listing,location.href);link.searchParams.set('id',t.listingId);$('listing').href=link;$('listing').hidden=false;
    $('status-control').hidden=!t.canManageListing;
    $('sold-toggle').setAttribute('aria-checked',String(t.listingStatus==='Sold'));
  }
  $('sold-toggle').addEventListener('click',async()=>{
    const t=thread;if(busy||!t?.canManageListing||!t.listingId||!['Available','Sold'].includes(t.listingStatus))return;
    const next=t.listingStatus==='Sold'?'Available':'Sold';
    if(!confirm(next==='Sold'?'Mark this device sold out? Pending offers will close for all buyers.':'Make this device available again? Closed offers will not reopen.'))return;
    const control=$('sold-toggle');control.disabled=true;busy=true;error();app.classList.add('r9-busy');
    try{
      await post(d.availability,{id:t.listingId,conversationId:t.id,source:'chat',status:next,expectedStatus:t.listingStatus});
      if(selected===t.id){deviceSignature='';dealSignature='';$('device-feedback').textContent=next==='Sold'?'Marked sold out. Pending offers closed.':'Available again.';$('device-feedback').hidden=false;}
    }catch(e){if(selected===t.id){$('device-feedback').textContent=e.message;$('device-feedback').hidden=false;}error(e.message);}
    finally{busy=false;app.classList.remove('r9-busy');await refresh();control.disabled=false;}
  });
  function drawDeal(t) {
    const sig=JSON.stringify([t.id,t.status,t.listingStatus,t.role,t.pending,t.accepted,t.canSend]);if(sig===dealSignature)return;dealSignature=sig;const out=$('offer-area'); out.replaceChildren(); $('offer-form').hidden=true;
    if(t.canSend===false){out.append(el('p','r9-empty','Offers unavailable for this conversation.'));return;}if(t.direct){out.append(el('p','r9-empty','This is a direct conversation. Open a device listing to negotiate a price.'));return;}
    if(t.accepted){const c=el('div','r9-offer-card');c.append(el('span','r9-eyebrow','AGREED PRICE'),el('strong','r9-offer-price',money(t.accepted.amount)),el('p','',t.listingStatus==='Sold'?'Historical agreement · listing marked sold out.':'Accepted. Arrange inspection and handover in chat.'));out.append(c);return;}
    if(t.status!=='Available'){out.append(el('p','r9-empty',t.listingStatus==='Sold'?'Sold out · negotiations closed. You can still chat.':'Listing is no longer available for new offers.'));return;}
    if(t.pending){const p=t.pending, c=el('div','r9-offer-card'); c.append(el('span','r9-eyebrow',p.mine?'YOUR PENDING OFFER':'OFFER RECEIVED'),el('strong','r9-offer-price',money(p.amount))); if(p.mine){c.append(el('p','','Waiting for the other party.'),button('Withdraw offer',()=>act('withdraw',p.id)));}else{c.append(button('Accept offer',()=>{if(confirm('Accept '+money(p.amount)+'? This is a price agreement, not a payment.'))act('accept',p.id);},true),button('Decline offer',()=>act('decline',p.id)));$('offer-form').hidden=false;$('offer-submit').textContent='Send counter offer';}out.append(c);}else if(t.role==='Buying'){$('offer-form').hidden=false;$('offer-submit').textContent='Send offer';out.append(el('p','r9-empty','Send a price you would like the seller to consider.'));}else out.append(el('p','r9-empty','Waiting for a buyer to make an offer.'));
  }
  function draw(t){$('options').hidden=false;$('mute-label').textContent=t.muted?'Unmute conversation':'Mute conversation';const safety=new URL(d.safety,location.href);safety.searchParams.set('id',t.otherId);$('safety-link').href=safety;older=older.filter(m=>m.id>(t.clearedThrough||0));$('role').textContent=t.role+' · PRIVATE CHAT';$('other').textContent=t.other;$('contact').hidden=!t.otherEmail;$('contact').textContent=t.otherEmail?`${t.otherEmail}${t.otherEmailVerified?' · verified email':' · unverified email'}`:'';$('title').textContent=t.title;const peerUrl=new URL(d.member,location.href);peerUrl.searchParams.set('id',t.otherId);$('peer-profile').href=peerUrl;$('peer-profile').hidden=!t.otherId;$('send-form').hidden=t.canSend===false;app.dataset.direct=String(!!t.direct);if(t.canSend===false)error('Sending is unavailable. Check friendship, blocking or account restrictions.');else if($('error').textContent.startsWith('Sending is unavailable'))error();drawFeed(t);drawDevice(t);drawDeal(t);if(offerFocus&&!t.direct){offerFocus=false;panel('deal');if(!$('offer-form').hidden&&isMouse())$('amount').focus({preventScroll:true});}else if(focusNext||t.direct&&app.dataset.nx98Panel==='deal'){offerFocus=false;focusNext=false;panel('chat');if(t.canSend!==false)focusComposer();}}
  async function refresh(){if(refreshing){again=true;return;}refreshing=true;const gen=generation;try{rows=await get(d.inbox);if(!selected&&rows.length){selected=rows[0].id;}inbox();if(selected){const id=selected;const t=await get(d.thread,{id,...(older.length?{oldest:older[0].id}:{})});if(gen!==generation||id!==selected)return;if(t.closedOfferIds?.length){const ids=new Set(t.closedOfferIds);older=older.map(m=>ids.has(m.id)?{...m,offerState:'Closed'}:m);}if(t.unsentIds?.length){const ids=new Set(t.unsentIds);older=older.map(m=>ids.has(m.id)?{...m,kind:'Unsent',body:'',photoUrl:null}:m);}thread=t;draw(t);renderRemoteTyping();const last=t.messages.at(-1);if(last&&$('feed').getClientRects().length&&!document.hidden&&document.hasFocus()&&t.messages.some(m=>!m.mine&&!m.read))await post(d.read,{id,through:last.id});}}catch(e){error(e.message);}finally{refreshing=false;if(again){again=false;refresh();}}}
  async function mutate(url,values,onSuccess){if(busy||!selected)return;const id=selected;busy=true;error();app.classList.add('r9-busy');try{await post(url,{id,...values});if(id===selected)onSuccess?.();}catch(e){error(e.message);}finally{busy=false;app.classList.remove('r9-busy');refresh();}}
  $('mute').addEventListener('click',()=>{if(thread)mutate(d.preference,{operation:thread.muted?'unmute':'mute'});});
  $('delete').addEventListener('click',async()=>{if(!selected||busy||!confirm('Delete this conversation for you? The other member keeps their copy. New messages can reopen the chat.'))return;busy=true;try{await post(d.preference,{id:selected,operation:'delete'});location.assign(location.pathname);}catch(e){error(e.message);}finally{busy=false;}});
  const act=(operation,offerId)=>{if(thread?.status==='Available')mutate(d.offer,{operation,offerId});};
  $('send-form').addEventListener('submit',e=>{e.preventDefault();const value=$('body').value.trim();if(!busy&&(value||attachment)){stopTyping();closeEmoji();closeGif();if(attachment){sendPhoto(value);}else mutate(d.send,{body:value},()=>{if($('body').value.trim()===value)$('body').value='';ownSend=true;focusComposer();});}});
  $('offer-form').addEventListener('submit',e=>{e.preventDefault();if(!thread||thread.status!=='Available')return;const p=thread.pending;const amount=$('amount').value;mutate(d.offer,{operation:p?'counter':'new',...(p?{offerId:p.id}:{}),amount},()=>{$('amount').value='';});});
  $('search').addEventListener('input',inbox);
  // SignalR JSON protocol, WebSocket-only notification channel. HTTP polling is the fallback.
  const RS='\x1e'; function status(on){live=on;if(!on){stopTyping(false);clearRemoteTyping();}$('live').textContent=on?'● Live connection':'Updates every 4 seconds';$('live').classList.toggle('online',on);}
  function connect(){if(ws&&(ws.readyState===0||ws.readyState===1))return;if(Date.now()<retryAt)return;retryAt=Date.now()+10000;try{const u=new URL(d.hub,location.href);u.protocol=u.protocol==='https:'?'wss:':'ws:';const socket=new WebSocket(u);ws=socket;let handshake=false, buffer='';lastFrame=Date.now();socket.onopen=()=>socket.send(JSON.stringify({protocol:'json',version:1})+RS);socket.onmessage=e=>{if(ws!==socket)return;lastFrame=Date.now();buffer+=e.data;const parts=buffer.split(RS);buffer=parts.pop();try{for(const part of parts){if(!part)continue;const m=JSON.parse(part);if(!handshake){if(m.error)throw Error(m.error);handshake=true;status(true);refresh();continue;}if(m.type===1&&m.target==='ConnectChanged'){window.dispatchEvent(new Event('marketplace:connect-changed'));refresh();}if(m.type===1&&m.target==='ConnectTyping'&&Array.isArray(m.arguments))receiveTyping(...m.arguments);if(m.type===7)socket.close();}}catch{socket.close();}};socket.onclose=()=>{if(ws===socket){status(false);retryAt=Date.now()+10000;}};socket.onerror=()=>socket.close();}catch{status(false);}}
  // R9.4 ephemeral typing state. Never transmit draft text.
  let typingId=null, lastTypingSent=0, idleTimer=0, heartbeat=0;
  const remoteTyping=new Map(); let remoteExpiry=0;
  function emitTyping(id,active){
    if(!live||ws?.readyState!==1||!id)return false;
    try{ws.send(JSON.stringify({type:1,target:'SetTyping',arguments:[id,active]})+RS);return true;}catch{return false;}
  }
  function stopTyping(notify=true){
    clearTimeout(idleTimer);clearInterval(heartbeat);idleTimer=heartbeat=0;
    if(notify&&typingId!==null)emitTyping(typingId,false);
    typingId=null;lastTypingSent=0;
  }
  function pulseTyping(){
    if(!selected||!thread||document.hidden||!$('body').value.trim()||!live){stopTyping();return;}
    if(typingId!==selected){stopTyping();typingId=selected;}
    if(Date.now()-lastTypingSent>=1800&&emitTyping(typingId,true))lastTypingSent=Date.now();
    clearTimeout(idleTimer);idleTimer=setTimeout(stopTyping,2600);
    if(!heartbeat)heartbeat=setInterval(()=>{
      if(typingId!==null&&Date.now()-lastTypingSent>=1800&&emitTyping(typingId,true))lastTypingSent=Date.now();
    },2000);
  }
  function renderRemoteTyping(){
    clearTimeout(remoteExpiry);remoteExpiry=0;const now=Date.now();
    for(const [source,until] of remoteTyping)if(until<=now)remoteTyping.delete(source);
    const visible=remoteTyping.size>0&&!!thread;
    if(visible)$('typing-label').textContent=`${thread.other} is typing…`;
    $('typing').hidden=!visible;
    if(remoteTyping.size)remoteExpiry=setTimeout(renderRemoteTyping,Math.max(1,Math.min(...remoteTyping.values())-now));
  }
  function clearRemoteTyping(){remoteTyping.clear();renderRemoteTyping();}
  function receiveTyping(id,source,active){
    if(Number(id)!==selected||typeof source!=='string'||typeof active!=='boolean')return;
    if(active)remoteTyping.set(source,Date.now()+5500);else remoteTyping.delete(source);
    renderRemoteTyping();
  }
  $('body').addEventListener('input',pulseTyping);
  $('body').addEventListener('blur',stopTyping);
  $('body').addEventListener('keydown',e=>{
    if(e.key==='Enter'&&!e.shiftKey&&!e.isComposing&&e.keyCode!==229&&!e.repeat){e.preventDefault();if(($('body').value.trim()||attachment)&&!busy)$('send-form').requestSubmit();}
  });
  document.addEventListener('visibilitychange',()=>{if(document.hidden){stopTyping();clearRemoteTyping();}});
  window.addEventListener('pagehide',()=>stopTyping());
  const emojiGroups={"Smileys": "😀 😃 😄 😁 😆 😅 😂 🤣 🥲 ☺️ 😊 😇 🙂 🙃 😉 😌 😍 🥰 😘 😗 😙 😚 😋 😛 😝 😜 🤪 🤨 🧐 🤓 😎 🥸 🤩 🥳 😏 😒 😞 😔 😟 😕 🙁 ☹️ 😣 😖 😫 😩 🥺 😢 😭 😤 😠 😡 🤬 🤯 😳 🥵 🥶 😱 😨 😰 😥 😓 🤗 🤔 🫣 🤭 🫢 🫡 🤫 🤥 😶 😐 😑 😬 🙄 😯 😦 😧 😮 😲 🥱 😴 🤤 😪 😵 🤐 🥴 🤢 🤮 🤧 😷 🤒 🤕 🤑 🤠 😈 👿 👹 👺 🤡 💩 👻 💀 ☠️ 👽 👾 🤖 🎃", "People & hands": "👋 🤚 🖐️ ✋ 🖖 👌 🤌 🤏 ✌️ 🤞 🫰 🤟 🤘 🤙 👈 👉 👆 🖕 👇 ☝️ 👍 👎 ✊ 👊 🤛 🤜 👏 🙌 🫶 👐 🤲 🤝 🙏 ✍️ 💅 🤳 💪 🦾 🦵 🦿 🦶 👂 👃 🧠 👀 👁️ 👶 🧒 👦 👧 🧑 👨 👩 🧔 👴 👵 🙍 🙎 🙅 🙆 💁 🙋 🧏 🙇 🤦 🤷 🧑‍💻 👨‍💻 👩‍💻 🧑‍🎓 👨‍🎓 👩‍🎓 🧑‍🏫 👩‍🏫 👨‍🏫 🧑‍🔧 👨‍🔧 👩‍🔧", "Hearts": "❤️ 🩷 🧡 💛 💚 💙 🩵 💜 🤎 🖤 🩶 🤍 💔 ❤️‍🔥 ❤️‍🩹 ❣️ 💕 💞 💓 💗 💖 💘 💝 💟 ♥️ 💌 💋 💯 ✨ 🔥 ⭐ 🌟 🎉", "Animals & nature": "🐶 🐱 🐭 🐹 🐰 🦊 🐻 🐼 🐨 🐯 🦁 🐮 🐷 🐸 🐵 🐔 🐧 🐦 🐤 🦆 🦉 🦋 🐝 🐛 🐢 🐍 🦎 🐙 🐠 🐟 🐬 🐳 🦈 🦀 🐘 🦒 🦓 🐎 🐕 🐈 🐇 🌵 🎄 🌲 🌳 🌴 🌱 🌿 🍀 🍁 🍂 🍃 🌷 🌹 🌺 🌸 🌼 🌻 🌎 🌍 🌏 🌕 🌙 ☀️ 🌈 ☁️ 🌧️ ⛈️ ❄️ 💧", "Food & drink": "🍏 🍎 🍐 🍊 🍋 🍌 🍉 🍇 🍓 🫐 🍈 🍒 🍑 🥭 🍍 🥥 🥝 🍅 🥑 🍆 🥦 🥬 🥒 🌶️ 🌽 🥕 🧄 🧅 🍞 🥐 🥖 🧀 🍳 🥚 🥞 🧇 🍗 🍖 🍔 🍟 🍕 🌭 🥪 🌮 🌯 🍜 🍝 🍲 🍛 🍣 🍱 🥟 🍤 🍚 🍙 🍘 🍦 🍧 🍨 🍩 🍪 🎂 🍰 🧁 🍫 🍬 🍿 ☕ 🍵 🧃 🥤 🧋 🥛 🧊", "Activities": "⚽ 🏀 🏈 ⚾ 🎾 🏐 🏉 🎱 🏓 🏸 🥊 🥋 🏆 🥇 🥈 🥉 🎯 🎮 🕹️ 🎲 🧩 🎨 🎭 🎤 🎧 🎼 🎹 🥁 🎸 🎺 🎻 🎬 🎪 🎟️ 🎫 🏋️ 🚴 🏊 🏃 🧘 🛹 🏄", "Travel": "🚗 🚕 🚙 🚌 🚎 🏎️ 🚓 🚑 🚒 🚚 🚛 🚜 🛵 🏍️ 🚲 🛴 🚂 🚆 🚇 🚊 🚉 ✈️ 🛫 🛬 🚁 🚀 🛸 🚢 ⛵ 🛶 ⚓ 🗺️ 🧭 🏠 🏡 🏢 🏫 🏨 🏥 🏦 🏪 🏬 🏭 🏰 🗼 🗽 ⛰️ 🏔️ 🏕️ 🏖️ 🏝️ 🌅 🌆 🌃", "Tech & objects": "💻 🖥️ 🖨️ ⌨️ 🖱️ 🖲️ 💽 💾 💿 📀 📱 ☎️ 📞 📟 📠 📺 📻 🎙️ 🎚️ 🎛️ 🧭 ⏱️ ⏰ ⌚ 🔋 🪫 🔌 💡 🔦 🕯️ 🧯 🛒 📦 📷 📸 📹 🎥 🔍 🔎 🔒 🔓 🔐 🔑 🗝️ 🛠️ 🔧 🔨 ⚙️ 🧰 🧲 💰 💵 💴 💶 💷 💳 🧾 🏷️ 🛍️ 🎁 🎀 🎈 🎊 📝 📚 📖 📌 📍 📎 📁 📅 📆 ✉️ 📩 📬 📮 🗑️", "Symbols": "✅ ❌ ❎ ⚠️ 🚫 ⛔ 🛑 ♻️ 🔰 ✔️ ☑️ ➕ ➖ ➗ ✖️ ❓ ❔ ❕ ❗ ‼️ ⁉️ 🔴 🟠 🟡 🟢 🔵 🟣 ⚫ ⚪ 🟤 🟥 🟧 🟨 🟩 🟦 🟪 ⬛ ⬜ ▶️ ⏸️ ⏹️ ⏺️ ⏩ ⏪ 🔁 🔂 🔀 🔼 🔽 ⬆️ ⬇️ ⬅️ ➡️ ↗️ ↘️ ↙️ ↖️ 🔔 🔕 🎵 🎶 💬 💭 🗨️ 🛡️ ♾️ ©️ ®️ ™️", "Flags": "🇲🇲 🇹🇭 🇸🇬 🇲🇾 🇻🇳 🇮🇩 🇵🇭 🇰🇭 🇱🇦 🇧🇳 🇨🇳 🇯🇵 🇰🇷 🇮🇳 🇵🇰 🇧🇩 🇬🇧 🇺🇸 🇨🇦 🇦🇺 🇳🇿 🇫🇷 🇩🇪 🇮🇹 🇪🇸 🇦🇪 🇸🇦 🇹🇷 🇪🇺 🏳️ 🏴 🏁 🏳️‍🌈", "Skin tones": "👍🏻 👍🏼 👍🏽 👍🏾 👍🏿 👎🏻 👎🏼 👎🏽 👎🏾 👎🏿 👋🏻 👋🏼 👋🏽 👋🏾 👋🏿 🙏🏻 🙏🏼 🙏🏽 🙏🏾 🙏🏿 👏🏻 👏🏼 👏🏽 👏🏾 👏🏿 🙌🏻 🙌🏼 🙌🏽 🙌🏾 🙌🏿 🤝🏻 🤝🏼 🤝🏽 🤝🏾 🤝🏿 💪🏻 💪🏼 💪🏽 💪🏾 💪🏿 ✊🏻 ✊🏼 ✊🏽 ✊🏾 ✊🏿 👊🏻 👊🏼 👊🏽 👊🏾 👊🏿 👌🏻 👌🏼 👌🏽 👌🏾 👌🏿 🤞🏻 🤞🏼 🤞🏽 🤞🏾 🤞🏿 🫶🏻 🫶🏼 🫶🏽 🫶🏾 🫶🏿 🤟🏻 🤟🏼 🤟🏽 🤟🏾 🤟🏿 🤙🏻 🤙🏼 🤙🏽 🤙🏾 🤙🏿 👈🏻 👈🏼 👈🏽 👈🏾 👈🏿 👉🏻 👉🏼 👉🏽 👉🏾 👉🏿 👆🏻 👆🏼 👆🏽 👆🏾 👆🏿 👇🏻 👇🏼 👇🏽 👇🏾 👇🏿 ✋🏻 ✋🏼 ✋🏽 ✋🏾 ✋🏿"};
  let emojiGroup='Smileys', caret=[0,0];
  const rememberCaret=()=>{caret=[$('body').selectionStart,$('body').selectionEnd];};
  for(const event of ['input','click','keyup','select','blur'])$('body').addEventListener(event,rememberCaret);
  function closeEmoji(){ $('emoji-picker').hidden=true;$('emoji-toggle').setAttribute('aria-expanded','false'); }
  function insertEmoji(symbol){
    const field=$('body'),[start,end]=caret.map(n=>Math.min(n,field.value.length));
    if(field.value.length-(end-start)+symbol.length>field.maxLength){error('Message limit is 2000 characters.');return;}
    field.setRangeText(symbol,start,end,'end');field.focus({preventScroll:true});rememberCaret();field.dispatchEvent(new Event('input',{bubbles:true}));
  }
  function drawEmoji(){
    const tabs=$('emoji-categories'),grid=$('emoji-grid');tabs.replaceChildren();grid.replaceChildren();
    for(const name of Object.keys(emojiGroups)){const b=button(name,()=>{emojiGroup=name;drawEmoji();tabs.querySelector('[aria-pressed="true"]')?.focus();});b.className='r94-category';b.setAttribute('aria-pressed',String(name===emojiGroup));tabs.append(b);}
    for(const symbol of emojiGroups[emojiGroup].split(' ')){const b=button(symbol,()=>insertEmoji(symbol));b.className='r94-emoji';b.setAttribute('aria-label','Insert '+symbol);grid.append(b);}
  }
  $('emoji-toggle').addEventListener('pointerdown',rememberCaret);
  $('emoji-toggle').addEventListener('click',()=>{closeGif();if(!$('emoji-picker').hidden){closeEmoji();return;}drawEmoji();$('emoji-picker').hidden=false;$('emoji-toggle').setAttribute('aria-expanded','true');});
  $('emoji-close').addEventListener('click',()=>{closeEmoji();$('emoji-toggle').focus();});
  document.addEventListener('pointerdown',e=>{if(!$('emoji-picker').hidden&&!$('send-form').contains(e.target))closeEmoji();});
  document.addEventListener('keydown',e=>{if(e.key==='Escape'&&!$('emoji-picker').hidden){closeEmoji();$('emoji-toggle').focus();}});
  function clearPhoto(){if(previewUrl)URL.revokeObjectURL(previewUrl);previewUrl=null;attachment=null;$('photo-input').value='';$('photo-preview').hidden=true;$('photo-thumb').removeAttribute('src');}
  $('photo-toggle').addEventListener('click',()=>{closeGif();closeEmoji();if(!busy)$('photo-input').click();});
  $('photo-clear').addEventListener('click',()=>{if(!busy)clearPhoto();});
  $('photo-input').addEventListener('change',()=>{const file=$('photo-input').files[0];clearPhoto();if(!file)return;if(file.size>5*1024*1024||!['image/jpeg','image/png','image/webp','image/gif'].includes(file.type)){error('Choose a JPG, PNG, WebP or GIF up to 5 MB.');return;}attachment=file;previewUrl=URL.createObjectURL(file);$('photo-thumb').src=previewUrl;$('photo-label').textContent=file.name;$('photo-preview').hidden=false;error();});
  async function sendPhoto(body){if(!selected||!attachment||busy)return;const id=selected,file=attachment;busy=true;app.classList.add('r9-busy');error();try{const form=new FormData();form.append('id',id);form.append('body',body);form.append('photo',file);await request(d.photo,{method:'POST',headers:{'RequestVerificationToken':token},body:form});if(id===selected){clearPhoto();if($('body').value.trim()===body)$('body').value='';ownSend=true;focusComposer();}}catch(e){error(e.message);}finally{busy=false;app.classList.remove('r9-busy');refresh();}}
  // Bundled original animations. No third-party search, credentials or runtime API.
  const reactions=[
    ['hello','Hello','hi wave hey'],['thanks','Thanks','thank you gratitude'],
    ['love','Love','heart like adore'],['laugh','LOL','funny laugh haha'],
    ['wow','Wow','surprised amazing'],['nice','Nice','great cool good'],
    ['deal','Deal','agree handshake offer'],['thinking','Thinking','hmm question wait'],
    ['celebrate','Celebrate','party congrats congratulations'],['sad','Sad','sorry upset'],
    ['sold','Sold','sale success done'],['typing','One sec','wait typing brb']
  ];
  let gifSelection=0;
  const gifPath=id=>new URL(d.gifBase+id+'.gif',location.href);
  function closeGif(){gifSelection++;$('gif-panel').hidden=true;$('gif-toggle').setAttribute('aria-expanded','false');$('gif-results').replaceChildren();}
  function drawGif(){
    const q=$('gif-query').value.trim().toLowerCase(),out=$('gif-results');out.replaceChildren();
    for(const [id,label,tags] of reactions.filter(r=>r.join(' ').toLowerCase().includes(q))){
      const b=button('',()=>chooseGif(id,label));b.className='nx995-gif-card';b.setAttribute('aria-label','Select '+label+' GIF');
      const img=el('img','');img.src=gifPath(id);img.alt='';img.loading='lazy';b.append(img,el('span','',label));out.append(b);
    }
    if(!out.children.length)out.append(el('p','','No matching reactions. Try another word.'));
  }
  async function chooseGif(id,label){
    if(busy||!thread||thread.canSend===false)return;
    const seq=++gifSelection,conversation=selected;
    try{
      const r=await request(gifPath(id),{cache:'default'});
      const blob=await r.blob();
      if(seq!==gifSelection||conversation!==selected||busy)return;
      if(blob.type!=='image/gif'||blob.size>5*1024*1024)throw Error('Local reaction could not be loaded.');
      clearPhoto();attachment=new File([blob],label+'.gif',{type:'image/gif'});previewUrl=URL.createObjectURL(attachment);
      $('photo-thumb').src=previewUrl;$('photo-label').textContent=label+' · GIF';$('photo-preview').hidden=false;
      closeGif();error();focusComposer();
    }catch(e){if(seq===gifSelection)error(e.message);}
  }
  $('gif-toggle').addEventListener('click',()=>{if(!$('gif-panel').hidden){closeGif();return;}if(busy)return;closeEmoji();$('gif-panel').hidden=false;$('gif-toggle').setAttribute('aria-expanded','true');$('gif-query').value='';drawGif();if(isMouse())$('gif-query').focus();});
  $('gif-close').addEventListener('click',()=>{closeGif();$('gif-toggle').focus();});
  $('gif-query').addEventListener('input',drawGif);
  $('gif-query').addEventListener('keydown',e=>{if(e.key==='Enter')e.preventDefault();});
  document.addEventListener('pointerdown',e=>{if(!$('gif-panel').hidden&&!$('send-form').contains(e.target))closeGif();});
  document.addEventListener('keydown',e=>{if(e.key==='Escape'&&!$('gif-panel').hidden){closeGif();$('gif-toggle').focus();}});
  status(false);connect();refresh();setInterval(()=>{if(!live||Date.now()-lastFrame>30000){if(ws&&(ws.readyState===1||ws.readyState===0)&&Date.now()-lastFrame>30000)ws.close();connect();refresh();}},4000);setInterval(()=>{if(live&&ws?.readyState===1)ws.send(JSON.stringify({type:6})+RS);},12000);setInterval(refresh,25000);window.addEventListener('focus',refresh);document.addEventListener('visibilitychange',()=>{if(!document.hidden)refresh();});
})();
