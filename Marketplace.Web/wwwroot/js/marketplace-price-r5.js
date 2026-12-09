/* Studio R5: progressive price-range controls; original GET fields remain canonical. */
(() => {
  const fmt = new Intl.NumberFormat('en-US', {maximumFractionDigits: 2});
  document.querySelectorAll('[data-price-slider]').forEach(root => {
    const fallback = root.querySelector('.studio-price-fallback');
    const minField = root.querySelector('[name=minPrice]');
    const maxField = root.querySelector('[name=maxPrice]');
    if (!fallback || !minField || !maxField) return;
    const initialCap = Math.max(20000000, Number(root.dataset.ceiling) || 0);
    let cap = initialCap;
    const ui = document.createElement('div');
    ui.className = 'studio-range-ui';
    ui.innerHTML = `<div class="studio-range-heading">Budget <span>MMK</span></div><label>Minimum <output data-lo></output><input type="range" data-low min="0" step="1" aria-label="Minimum price in MMK"></label><label>Maximum <output data-hi></output><input type="range" data-high min="0" step="1" aria-label="Maximum price in MMK"></label><div class="studio-range-band" aria-hidden="true"><i></i></div><div class="studio-range-scale"><span>0</span><span data-cap></span></div><button type="button" class="studio-range-reset">Reset sliders</button>`;
    const lo=ui.querySelector('[data-low]'), hi=ui.querySelector('[data-high]');
    const paint = () => {
      const a=Number(lo.value), b=Number(hi.value);
      ui.querySelector('[data-lo]').textContent = minField.value === '' ? 'Any' : fmt.format(Number(minField.value));
      ui.querySelector('[data-hi]').textContent = maxField.value === '' ? 'Any' : fmt.format(Number(maxField.value));
      ui.querySelector('[data-cap]').textContent=fmt.format(cap);
      lo.setAttribute('aria-valuetext', fmt.format(a)+' MMK'); hi.setAttribute('aria-valuetext',fmt.format(b)+' MMK');
      const bar=ui.querySelector('i'); bar.style.left=(a/cap*100)+'%'; bar.style.width=((b-a)/cap*100)+'%';
    };
    const sync = () => {
      cap=Math.max(initialCap, Math.ceil(Number(minField.value || 0)/1000000)*1000000, Math.ceil(Number(maxField.value || 0)/1000000)*1000000);
      lo.max=hi.max=String(cap);
      lo.value=String(Math.min(cap, Math.max(0,Number(minField.value || 0))));
      hi.value=maxField.value==='' ? String(cap) : String(Math.min(cap,Math.max(0,Number(maxField.value))));
      if(Number(lo.value)>Number(hi.value)) lo.value=hi.value;
      paint();
    };
    lo.addEventListener('input',()=>{lo.value=String(Math.min(Number(lo.value),Number(hi.value)));minField.value=Number(lo.value)===0?'':lo.value;paint();});
    hi.addEventListener('input',()=>{hi.value=String(Math.max(Number(hi.value),Number(lo.value)));maxField.value=Number(hi.value)===cap?'':hi.value;paint();});
    // Larger keyboard steps, while pointer/touch retains fine-grained selection.
    for(const el of [lo,hi]) el.addEventListener('keydown',e=>{if(!['ArrowLeft','ArrowRight','ArrowDown','ArrowUp','PageUp','PageDown'].includes(e.key))return;e.preventDefault();const d=['ArrowLeft','ArrowDown','PageDown'].includes(e.key)?-1:1;const step=e.key.startsWith('Page')?100000:10000;el.value=String(Number(el.value)+d*step);el.dispatchEvent(new Event('input'));});
    ui.querySelector('.studio-range-reset').addEventListener('click',()=>{minField.value=maxField.value='';sync();});
    root.addEventListener('price:sync',sync);
    root.append(ui);fallback.hidden=true;sync();
  });
})();
