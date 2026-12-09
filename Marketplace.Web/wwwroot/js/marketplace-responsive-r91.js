/* Progressive disclosure only; preserve original forms, filters, ids and event listeners. */
(() => {
  'use strict';
  const specs = [
    ['.studio-home-left', 'Browse & budget', '(max-width: 1279px), (pointer: coarse), (pointer: none), (hover: none)'],
    ['.mp-filter-rail', 'Filters & price range', '(max-width: 1279px), (pointer: coarse), (pointer: none), (hover: none)'],
    ['.studio-home-right', 'Your workspace & shortcuts', '(max-width: 959px)'],
    ['.mp-browse-rail', 'Your workspace & shortcuts', '(max-width: 959px)'],
    ['.mp-detail-left', 'Explore similar categories & budget', '(max-width: 1279px), (pointer: coarse), (pointer: none), (hover: none)']
  ];
  for (const [selector, label, query] of specs) {
    const rail = document.querySelector(selector);
    if (!rail || rail.querySelector('.r91-rail-toggle')) continue;
    const media = window.matchMedia(query);
    const body = document.createElement('div');
    body.className = 'r91-rail-body';
    body.id = `r91-${selector.substring(1)}-content`;
    while (rail.firstChild) body.appendChild(rail.firstChild);
    const button = document.createElement('button');
    button.type = 'button'; button.className = 'r91-rail-toggle';
    button.setAttribute('aria-controls', body.id);
    const text = document.createElement('span'); text.textContent = label;
    const chevron = document.createElement('span'); chevron.className = 'r91-chevron'; chevron.textContent = '⌄'; chevron.setAttribute('aria-hidden', 'true');
    button.append(text, chevron); rail.append(button, body);
    let open = false;
    const sync = () => {
      // On desktop, the full rail is always visible. Retain compact preference on resize.
      const visible = !media.matches || open;
      if (!visible && body.contains(document.activeElement)) button.focus();
      body.hidden = !visible;
      button.setAttribute('aria-expanded', String(visible));
    };
    button.addEventListener('click', () => { open = !open; sync(); });
    if (media.addEventListener) media.addEventListener('change', sync); else media.addListener(sync);
    sync();
  }
})();
