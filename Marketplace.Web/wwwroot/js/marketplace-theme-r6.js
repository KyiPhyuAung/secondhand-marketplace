(() => {
  const root = document.documentElement, button = document.getElementById('studio-theme-toggle');
  function apply(theme) {
    root.dataset.theme = theme;
    if (button) { button.textContent = theme === 'dark' ? '☾ Studio Night' : '☀ Studio Light'; button.setAttribute('aria-pressed', String(theme === 'dark')); button.title = theme === 'dark' ? 'Switch to Studio Light' : 'Switch to Studio Night'; }
  }
  apply(root.dataset.theme === 'dark' ? 'dark' : 'light');
  button?.addEventListener('click', () => { const next = root.dataset.theme === 'dark' ? 'light' : 'dark'; apply(next); try { localStorage.setItem('marketplace-theme', next); } catch(e) {} });
  window.addEventListener('storage', e => { if (e.key === 'marketplace-theme') apply(e.newValue === 'dark' ? 'dark' : 'light'); });
})();
