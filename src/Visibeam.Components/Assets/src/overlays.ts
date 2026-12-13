const gap = 6;
const margin = 8;

const invokerOf = (panel: HTMLElement) => document.querySelector<HTMLElement>(`[popovertarget="${panel.id}"]`);

const place = (panel: HTMLElement) => {
  const invoker = invokerOf(panel);
  if (!invoker) {
    return;
  }

  const anchor = invoker.getBoundingClientRect();
  const size = panel.getBoundingClientRect();
  const fromEnd = panel.dataset.align === 'end';
  const left = fromEnd ? anchor.right - size.width : anchor.left;
  const below = anchor.bottom + gap;
  const fitsBelow = below + size.height <= innerHeight - margin || anchor.top < size.height + gap;
  panel.style.left = `${Math.max(margin, Math.min(left, innerWidth - size.width - margin))}px`;
  panel.style.top = `${fitsBelow ? below : anchor.top - gap - size.height}px`;
};

const itemsOf = (panel: HTMLElement) =>
  [...panel.querySelectorAll<HTMLElement>('[role="menuitem"], [role="menuitemradio"], [role="option"]')].filter(item => !item.hidden);

const focusFirst = (panel: HTMLElement) => {
  const items = itemsOf(panel);
  const preferred = panel.querySelector<HTMLElement>('[autofocus]') ?? items.find(item => item.getAttribute('aria-checked') === 'true') ?? items[0];
  preferred?.focus();
};

const onToggle = (event: Event) => {
  const panel = event.target as HTMLElement;
  if (!panel.matches?.('[popover]')) {
    return;
  }

  const isOpen = (event as ToggleEvent).newState === 'open';
  invokerOf(panel)?.setAttribute('aria-expanded', String(isOpen));
  if (isOpen) {
    place(panel);
    focusFirst(panel);
  }
};

const move = (items: HTMLElement[], event: KeyboardEvent): HTMLElement | undefined => {
  const index = items.indexOf(document.activeElement as HTMLElement);
  switch (event.key) {
    case 'ArrowDown':
      return items[(index + 1) % items.length];
    case 'ArrowUp':
      return items[(index - 1 + items.length) % items.length];
    case 'Home':
      return items[0];
    case 'End':
      return items[items.length - 1];
    default:
      return undefined;
  }
};

const byLetter = (items: HTMLElement[], letter: string) => {
  const index = items.indexOf(document.activeElement as HTMLElement);
  return [...items.slice(index + 1), ...items].find(item => item.textContent?.trim().toLowerCase().startsWith(letter.toLowerCase()));
};

const onKeyDown = (event: KeyboardEvent) => {
  const target = event.target as HTMLElement;
  const panel = target.closest<HTMLElement>('[data-roving]');
  if (panel) {
    const items = itemsOf(panel);
    const isTyping = target.matches('input');
    const next = isTyping && (event.key === 'Home' || event.key === 'End') ? undefined : move(items, event);
    const match = next ?? (!isTyping && event.key.length === 1 && !event.ctrlKey && !event.metaKey ? byLetter(items, event.key) : undefined);
    if (match) {
      event.preventDefault();
      match.focus();
    } else if (isTyping && event.key === 'Enter') {
      event.preventDefault();
      items[0]?.click();
    }
    return;
  }

  if (event.key === 'k' && (event.metaKey || event.ctrlKey)) {
    const dialog = document.querySelector<HTMLDialogElement>('dialog[data-command]');
    if (dialog && !dialog.open) {
      event.preventDefault();
      openDialog(dialog);
    }
  }
};

const openDialog = (dialog: HTMLDialogElement) => {
  const filter = dialog.querySelector<HTMLInputElement>('input[data-filter]');
  dialog.showModal();
  if (filter) {
    filter.value = '';
    applyFilter(filter);
  }
};

const applyFilter = (input: HTMLInputElement) => {
  const panel = input.closest<HTMLElement>('[data-roving]');
  const words = input.value.trim().toLowerCase().split(/\s+/);
  panel?.querySelectorAll<HTMLElement>('[role="option"]').forEach(item => {
    const text = item.textContent?.toLowerCase() ?? '';
    item.hidden = !words.every(word => text.includes(word));
  });
  const empty = panel?.querySelector<HTMLElement>('[data-no-match]');
  if (panel && empty) {
    empty.hidden = itemsOf(panel).length > 0;
  }
};

const isFilled = (form: HTMLFormElement | null) => {
  form?.querySelectorAll<HTMLInputElement | HTMLTextAreaElement>('input[required], textarea[required]').forEach(field => {
    field.value = field.value.trim() ? field.value : '';
  });
  return form?.checkValidity() === true;
};

let around: HTMLElement[] = [];

const rememberFocus = (event: FocusEvent) => {
  around = [];
  for (let element = event.target as HTMLElement | null; element; element = element.parentElement) {
    around.push(element);
  }
};

const keepFocus = () => {
  if (around.length === 0 || around[0].isConnected || document.activeElement !== document.body) {
    return;
  }

  const section = around.find(element => element.isConnected)?.closest('section, dialog');
  const next = section?.querySelector<HTMLElement>('a[href], button') ?? document.querySelector<HTMLElement>('[data-page-title]');
  next?.focus({ preventScroll: true });
};

const onClick = (event: MouseEvent) => {
  const target = event.target as HTMLElement;
  const opener = target.closest<HTMLElement>('[data-opens]');
  const dialog = opener && document.getElementById(opener.dataset.opens ?? '');
  if (dialog instanceof HTMLDialogElement) {
    openDialog(dialog);
    return;
  }

  if (target instanceof HTMLDialogElement) {
    target.close();
    return;
  }

  const copy = target.closest<HTMLElement>('[data-copy]');
  if (copy) {
    const text = document.getElementById(copy.dataset.copy ?? '')?.textContent ?? '';
    void navigator.clipboard.writeText(text).then(() => {
      copy.dataset.copied = 'true';
      setTimeout(() => delete copy.dataset.copied, 2000);
    });
    return;
  }

  const closer = target.closest<HTMLElement>('a, [data-closes]');
  if (closer instanceof HTMLButtonElement && closer.type === 'submit' && !isFilled(closer.form)) {
    return;
  }

  if (closer) {
    target.closest<HTMLElement>('[popover]')?.hidePopover();
    target.closest('dialog')?.close();
  }
};

const reveal = () => {
  document.querySelectorAll<HTMLElement>('[data-reveals]').forEach(row => {
    const current = row.querySelector<HTMLElement>('[aria-current]');
    if (!current || current === revealed.get(row)) {
      return;
    }

    revealed.set(row, current);
    row.scrollLeft = current.offsetLeft - row.offsetLeft - (row.clientWidth - current.offsetWidth) / 2;
  });
};

const revealed = new WeakMap<HTMLElement, HTMLElement>();

reveal();
new MutationObserver(reveal).observe(document.body, { childList: true, subtree: true, attributes: true, attributeFilter: ['aria-current'] });
new MutationObserver(keepFocus).observe(document.body, { childList: true, subtree: true });
document.addEventListener('focusin', rememberFocus);
document.addEventListener('toggle', onToggle, true);
document.addEventListener('keydown', onKeyDown);
document.addEventListener('click', onClick);
document.addEventListener('input', event => {
  if ((event.target as HTMLElement).matches('input[data-filter]')) {
    applyFilter(event.target as HTMLInputElement);
  }
});
addEventListener('resize', () => document.querySelectorAll<HTMLElement>('[popover]:popover-open').forEach(place));
addEventListener('scroll', () => document.querySelectorAll<HTMLElement>('[popover]:popover-open').forEach(place), { passive: true, capture: true });
