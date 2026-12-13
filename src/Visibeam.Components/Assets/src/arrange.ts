interface Listener {
  invokeMethodAsync: (name: string, id: string, to: number) => Promise<void>;
}

interface Drag {
  item: HTMLElement;
  pointer: number;
  startX: number;
  startY: number;
  x: number;
  y: number;
  isMoving: boolean;
  to: number;
  frame: number;
}

const threshold = 5;
const edge = 90;
const speed = 14;
const wide = 0.7;
const arrows = ['ArrowLeft', 'ArrowRight', 'ArrowUp', 'ArrowDown', 'Home', 'End'];

const swallow = (event: Event) => event.stopPropagation();

const distance = (box: DOMRect, x: number, y: number) =>
  Math.hypot(Math.max(box.left - x, 0, x - box.right), Math.max(box.top - y, 0, y - box.bottom));

export const arrange = (list: HTMLElement | null, listener: Listener) => {
  let drag: Drag | undefined;

  const items = () => [...(list?.children ?? [])].filter((item): item is HTMLElement => item instanceof HTMLElement && !!item.dataset.item);

  const clearMarks = () => items().forEach(item => delete item.dataset.drop);

  const aim = (current: Drag) => {
    clearMarks();
    const others = items().filter(item => item !== current.item);
    const boxes = others.map(item => item.getBoundingClientRect());
    const nearest = boxes.reduce((best, box, index) => (distance(box, current.x, current.y) < distance(boxes[best], current.x, current.y) ? index : best), 0);
    const box = boxes[nearest];
    if (!list || !box) {
      return;
    }

    const isWide = box.width > list.clientWidth * wide;
    const isBefore = isWide ? current.y < box.top + box.height / 2 : current.x < box.left + box.width / 2;
    others[nearest].dataset.drop = isWide ? (isBefore ? 'above' : 'below') : isBefore ? 'before' : 'after';
    current.to = nearest + (isBefore ? 0 : 1);
  };

  const follow = (current: Drag) => {
    current.item.style.translate = `${current.x - current.startX}px ${current.y - current.startY + scrollY}px`;
    aim(current);
  };

  const scroll = () => {
    const current = drag;
    if (!current?.isMoving) {
      return;
    }

    const step = current.y < edge ? -speed : current.y > innerHeight - edge ? speed : 0;
    if (step !== 0) {
      scrollBy(0, step);
      follow(current);
    }

    current.frame = requestAnimationFrame(scroll);
  };

  const finish = (isDropped: boolean) => {
    const current = drag;
    if (!current) {
      return;
    }

    drag = undefined;
    cancelAnimationFrame(current.frame);
    clearMarks();
    current.item.style.translate = '';
    delete current.item.dataset.dragged;
    if (current.isMoving) {
      addEventListener('click', swallow, true);
      setTimeout(() => removeEventListener('click', swallow, true));
    }

    if (isDropped && current.isMoving && current.to >= 0) {
      void listener.invokeMethodAsync('DropAsync', current.item.dataset.item ?? '', current.to);
    }
  };

  const onDown = (event: PointerEvent) => {
    const grip = (event.target as HTMLElement).closest<HTMLElement>('[data-grip]');
    const item = grip?.closest<HTMLElement>('[data-item]');
    if (!grip || !item || event.button !== 0 || list?.querySelector('[data-held]')) {
      return;
    }

    grip.setPointerCapture(event.pointerId);
    drag = { item, pointer: event.pointerId, startX: event.clientX, startY: event.clientY + scrollY, x: event.clientX, y: event.clientY, isMoving: false, to: -1, frame: 0 };
  };

  const onMove = (event: PointerEvent) => {
    if (!drag || event.pointerId !== drag.pointer) {
      return;
    }

    drag.x = event.clientX;
    drag.y = event.clientY;
    if (!drag.isMoving && Math.hypot(drag.x - drag.startX, drag.y + scrollY - drag.startY) > threshold) {
      drag.isMoving = true;
      drag.item.dataset.dragged = 'true';
      drag.frame = requestAnimationFrame(scroll);
    }

    if (drag.isMoving) {
      follow(drag);
    }
  };

  const onKey = (event: KeyboardEvent) => {
    if (event.key === 'Escape' && drag) {
      finish(false);
    }

    if (arrows.includes(event.key) && (event.target as HTMLElement).matches('[data-grip][aria-pressed="true"]')) {
      event.preventDefault();
    }
  };

  const onUp = () => finish(true);
  const onCancel = () => finish(false);

  list?.addEventListener('pointerdown', onDown);
  list?.addEventListener('pointermove', onMove);
  list?.addEventListener('pointerup', onUp);
  list?.addEventListener('pointercancel', onCancel);
  document.addEventListener('keydown', onKey);

  return {
    dispose: () => {
      finish(false);
      list?.removeEventListener('pointerdown', onDown);
      list?.removeEventListener('pointermove', onMove);
      list?.removeEventListener('pointerup', onUp);
      list?.removeEventListener('pointercancel', onCancel);
      document.removeEventListener('keydown', onKey);
    },
  };
};
