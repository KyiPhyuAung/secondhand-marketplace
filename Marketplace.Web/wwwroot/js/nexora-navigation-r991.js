(() => {
 'use strict';
 const header=document.querySelector('body.mp-body>header.mp-header');if(!header)return;
 const root=document.documentElement;
 let frame=0,last=-1;
 function measure(){frame=0;const h=Math.ceil(header.getBoundingClientRect().height);if(h!==last){last=h;root.style.setProperty('--nx991-header-h',`${h}px`);}}
 const schedule=()=>{if(!frame)frame=requestAnimationFrame(measure);};
 measure();
 if(window.ResizeObserver)new ResizeObserver(schedule).observe(header);
 addEventListener('resize',schedule,{passive:true});addEventListener('pageshow',schedule);window.visualViewport?.addEventListener('resize',schedule,{passive:true});
 document.fonts?.ready.then(schedule);
})();
