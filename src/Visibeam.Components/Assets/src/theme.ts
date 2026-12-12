export interface Theme {
  ink: string;
  ink2: string;
  ink3: string;
  rule: string;
  raised: string;
  guide: string;
  land: string;
  beam: string;
  wash: string;
  font: string;
}

export const readTheme = (element: Element): Theme => {
  const style = getComputedStyle(element);
  const read = (name: string) => style.getPropertyValue(name).trim();
  return {
    ink: read('--ink'),
    ink2: read('--ink-2'),
    ink3: read('--ink-3'),
    rule: read('--rule'),
    raised: read('--raised'),
    guide: read('--rule-2'),
    land: read('--land'),
    beam: read('--beam'),
    wash: read('--beam-wash'),
    font: style.fontFamily,
  };
};

export const prefersStillness = () => matchMedia('(prefers-reduced-motion: reduce)').matches;

export const onThemeChange = (listener: () => void) => {
  const observer = new MutationObserver(listener);
  observer.observe(document.documentElement, { attributes: true, attributeFilter: ['data-theme', 'style'] });
  const scheme = matchMedia('(prefers-color-scheme: dark)');
  scheme.addEventListener('change', listener);
  return () => {
    observer.disconnect();
    scheme.removeEventListener('change', listener);
  };
};
