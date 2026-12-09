(() => {
  'use strict';
  const root = document.documentElement;
  const form = document.getElementById('r7-palette-form');
  let saved = root.dataset.savedPalette || 'studio-blue';
  let desired = saved, saving = false;
  const status = document.getElementById('r7-preview-status');
  const say = text => { if (status) status.textContent = text; };
  const paint = value => {
    root.dataset.palette = value;
    form?.querySelectorAll('input[name="palette"]').forEach(r => r.checked = r.value === value);
  };
  async function persist() {
    if (!form || saving) return;
    saving = true;
    try {
      while (desired !== saved) {
        const target = desired;
        say('Saving your theme…');
        const body = new FormData(form); body.set('palette', target);
        const response = await fetch(form.action, {method:'POST', body, credentials:'same-origin', headers:{'X-Requested-With':'XMLHttpRequest','Accept':'application/json'}});
        if (!response.ok || response.redirected || !response.headers.get('content-type')?.includes('application/json')) throw new Error('Save failed');
        const data = await response.json();
        if (data.palette !== target) throw new Error('Unexpected palette');
        saved = target; root.dataset.savedPalette = saved;
      }
      say('Theme saved automatically ✓');
    } catch (error) {
      desired = saved; paint(saved); say('Could not confirm save. Select a theme again to retry.');
    } finally { saving = false; }
  }
  function select(value) { desired = value; paint(value); if (desired === saved && !saving) say('Your saved palette is active.'); else void persist(); }
  form?.addEventListener('change', e => { if (e.target.matches('input[name="palette"]')) select(e.target.value); });
  form?.addEventListener('submit', e => { e.preventDefault(); const selected = form.querySelector('input[name="palette"]:checked'); if (selected) select(selected.value); });
  document.getElementById('r7-reset-preview')?.addEventListener('click', () => select('studio-blue'));
  if (form) paint(saved);
  window.addEventListener('beforeunload', e => { if (saving || desired !== saved) { e.preventDefault(); e.returnValue = ''; } });
  window.addEventListener('pageshow', e => { if (e.persisted && form) window.location.reload(); });
  const modeButtons = document.querySelectorAll('[data-r7-mode]');
  const syncModes = () => modeButtons.forEach(b => b.setAttribute('aria-pressed', String(b.dataset.r7Mode === root.dataset.theme)));
  modeButtons.forEach(b => b.addEventListener('click', () => {
    if (root.dataset.theme !== b.dataset.r7Mode) document.getElementById('studio-theme-toggle')?.click();
    syncModes();
  }));
  new MutationObserver(syncModes).observe(root, {attributes:true,attributeFilter:['data-theme']});
  syncModes();
  const input = document.getElementById('avatar'), preview = document.getElementById('r7-photo-preview'), hint = document.getElementById('r7-photo-hint');
  let previewUrl = null;
  const original = preview?.innerHTML;
  input?.addEventListener('change', () => {
    if (previewUrl) { URL.revokeObjectURL(previewUrl); previewUrl = null; }
    if (preview) preview.innerHTML = original || '';
    input.setCustomValidity('');
    if (hint) hint.textContent = 'JPG, PNG or WebP · max 3 MB';
    const file = input.files?.[0]; if (!file || !preview) return;
    if (file.size > 3 * 1024 * 1024 || !['image/jpeg','image/png','image/webp'].includes(file.type)) {
      input.setCustomValidity('Choose a JPG, PNG or WebP image up to 3 MB.'); input.reportValidity(); return;
    }
    previewUrl = URL.createObjectURL(file);
    const img = new Image(); img.alt = 'Selected profile photo preview';
    img.onload = () => { if (img.src === previewUrl) { preview.replaceChildren(img); if(hint) hint.textContent = 'Preview ready · Upload to save.'; } };
    img.onerror = () => { if (img.src === previewUrl) { input.setCustomValidity('The selected image could not be opened.'); input.reportValidity(); } };
    img.src = previewUrl;
  });
  window.addEventListener('pagehide', () => { if (previewUrl) URL.revokeObjectURL(previewUrl); });
})();
