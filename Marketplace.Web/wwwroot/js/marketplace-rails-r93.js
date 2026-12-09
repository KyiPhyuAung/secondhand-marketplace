/* R9.3: visual sticky states, keyboard-accessible rails and result-first navigation. */
(() => {
  'use strict';
  const rails = [...document.querySelectorAll('.studio-home-left,.studio-home-right,.mp-filter-rail,.mp-browse-rail,.mp-detail-left,.mp-detail-right,.r7-profile-rail,.r9-inbox,.r9-deal,.nx-insights-rail')];
  const originalTab = new Map(rails.map(rail => [rail,rail.getAttribute('tabindex')]));
  let frame = 0;
  function update() {
    frame=0;
    for (const rail of rails) {
      if (getComputedStyle(rail).position !== 'sticky') {
        delete rail.dataset.r93Rail;
        const tab=originalTab.get(rail); if(tab===null) rail.removeAttribute('tabindex'); else rail.setAttribute('tabindex',tab);
        continue;
      }
      const rect=rail.getBoundingClientRect(), parent=rail.parentElement.getBoundingClientRect();
      const top=parseFloat(getComputedStyle(rail).top)||18;
      const state=parent.top<top && rect.bottom>=parent.bottom-2 && rect.top<top-1 ? 'docked' : parent.top<top && Math.abs(rect.top-top)<=2 ? 'following' : 'flow';
      if(rail.dataset.r93Rail!==state) rail.dataset.r93Rail=state;
      // Allow keyboard users to scroll the rail itself. Native wheel scroll chains to page at the edge.
      if(rail.scrollHeight>rail.clientHeight+2 && originalTab.get(rail)===null) rail.setAttribute('tabindex','0');
      else if(originalTab.get(rail)===null) rail.removeAttribute('tabindex');
    }
  }
  const schedule=()=>{if(!frame)frame=requestAnimationFrame(update);};
  addEventListener('scroll',schedule,{passive:true});addEventListener('resize',schedule,{passive:true});addEventListener('pageshow',schedule);
  if(window.ResizeObserver){const ro=new ResizeObserver(schedule);for(const rail of rails){ro.observe(rail);ro.observe(rail.parentElement);}}
  if(window.MutationObserver){const mo=new MutationObserver(schedule);for(const rail of rails)mo.observe(rail,{childList:true,subtree:true});}
  schedule();
  const result=document.getElementById('marketplaceResults');
  if(!result)return;
  let arrivalTimer=0, arrivalFrame=0;
  function showResults({focus=true, smooth=true, collapse=true}={}) {
    if(collapse){const toggle=document.querySelector('.mp-filter-rail .r91-rail-toggle');if(toggle && toggle.getClientRects().length && toggle.getAttribute('aria-expanded')==='true')toggle.click();}
    cancelAnimationFrame(arrivalFrame);
    arrivalFrame=requestAnimationFrame(()=>{
      if(focus)result.focus({preventScroll:true});
      result.scrollIntoView({block:'start',inline:'nearest',behavior:smooth && !matchMedia('(prefers-reduced-motion: reduce)').matches?'smooth':'instant'});
      result.removeAttribute('data-r93-arrival');void result.offsetWidth;result.setAttribute('data-r93-arrival','');
      clearTimeout(arrivalTimer);arrivalTimer=setTimeout(()=>result.removeAttribute('data-r93-arrival'),800);
      schedule();
    });
  }
  window.marketplaceR93ShowResults=showResults;
  // Cross-page quick links and GET forms use a standard URL fragment. Preserve normal Back/Forward restoration.
  const nav=performance.getEntriesByType('navigation')[0];
  if(location.hash==='#marketplaceResults' && (!nav || nav.type==='navigate')) showResults({smooth:false});
})();
