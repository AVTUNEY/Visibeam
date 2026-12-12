import type { Properties } from './types';

const nameAttribute = 'data-track';
const propertyPrefix = `${nameAttribute}-`;

type Track = (name: string, properties: Properties, onHook: (hook: Promise<unknown>) => void) => void;

const readProperties = (element: Element): Properties =>
  Object.fromEntries(
    element
      .getAttributeNames()
      .filter(name => name.startsWith(propertyPrefix))
      .map(name => [name.slice(propertyPrefix.length), element.getAttribute(name)]),
  );

const leavesThisPage = (event: MouseEvent, link: HTMLAnchorElement) =>
  !!link.href &&
  (!link.target || link.target === '_self') &&
  !link.hasAttribute('download') &&
  event.button === 0 &&
  !(event.ctrlKey || event.metaKey || event.shiftKey || event.altKey);

export const watchClicks = (track: Track) =>
  document.addEventListener(
    'click',
    event => {
      const element = (event.target as Element | null)?.closest?.(`[${nameAttribute}]`);
      const name = element?.getAttribute(nameAttribute);
      if (!element || !name) {
        return;
      }

      track(name, readProperties(element), hook => {
        const link = element.closest('a');
        if (link && leavesThisPage(event, link)) {
          event.preventDefault();
          const leave = () => setTimeout(() => location.assign(link.href));
          hook.then(leave, leave);
        }
      });
    },
    true,
  );
