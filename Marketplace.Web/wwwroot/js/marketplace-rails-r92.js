/* Native sticky handles bounds; JS adjusts only the inset of tall rails, never position via transforms. */
(() => {
  'use strict';
  const rails = Array.from(document.querySelectorAll('.studio-home-left,.studio-home-right,.mp-filter-rail,.mp-browse-rail,.mp-detail-left,.mp-detail-right'));
  if (!rails.length) return;
  const gap = 18;
  const states = new Map();
  let lastY = window.scrollY, frame = 0;
  const clamp = (n, lo, hi) => Math.max(lo, Math.min(hi,n));
  function update() {
    frame = 0;
    const y = window.scrollY, delta = y-lastY, height = document.documentElement.clientHeight;
    lastY = y;
    // Snapshot layout first; apply changes second to avoid repeated reflows per rail.
    const items = rails.map(rail => {
      if (getComputedStyle(rail).position !== 'sticky') return {rail, enabled:false};
      const rect = rail.getBoundingClientRect();
      const parent = rail.parentElement.getBoundingClientRect();
      const min = Math.min(gap, height-rect.height-gap);
      const old = states.get(rail);
      // On direction changes the current visual position is maintained until an edge is reached.
      const top = min === gap ? gap : clamp(old && old.height === rect.height && old.viewport === height ? old.rectTop-delta : rect.top, min, gap);
      return {rail,enabled:true,top,height:rect.height,viewport:height,parent};
    });
    for (const it of items) {
      if (!it.enabled) { it.rail.style.removeProperty('--r92-top'); delete it.rail.dataset.r92State; states.delete(it.rail); continue; }
      const next = `${it.top}px`;
      if (it.rail.style.getPropertyValue('--r92-top') !== next) it.rail.style.setProperty('--r92-top',next);
    }
    for (const it of items) {
      if (!it.enabled) continue;
      const rect=it.rail.getBoundingClientRect();
      // Grid boundary limits sticky movement before the footer. A short page may have no travel.
      const atEnd = y>0 && it.parent.top<gap && rect.bottom>=it.parent.bottom-2 && rect.top<it.top-1;
      const following = y>0 && it.parent.top<gap && Math.abs(rect.top-it.top)<=2;
      const state=atEnd?'docked':following?'following':'flow';
      if (it.rail.dataset.r92State!==state) it.rail.dataset.r92State=state;
      states.set(it.rail,{rectTop:rect.top,height:it.height,viewport:it.viewport});
    }
  }
  const schedule=()=>{if (!frame) frame=requestAnimationFrame(update);};
  window.addEventListener('scroll',schedule,{passive:true});
  window.addEventListener('resize',schedule,{passive:true});
  window.addEventListener('pageshow',schedule);
  if (window.ResizeObserver) {const ro=new ResizeObserver(schedule); for (const rail of rails) {ro.observe(rail);ro.observe(rail.parentElement);}}
  schedule();
})();
