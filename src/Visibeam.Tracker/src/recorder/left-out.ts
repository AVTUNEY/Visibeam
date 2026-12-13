export const mark = 'data-no-record';
export const maskMark = 'data-mask';

const secretNames = ['passw', 'pwd', 'cardn', 'card-n', 'card_n', 'ccnum', 'cc-n', 'cc_n', 'cvc', 'cvv', 'csc', 'iban', 'security', 'expir', 'pin-', 'otp', 'token', 'secret'];

export const frames = ['iframe', 'object', 'embed'];

const always = [
  `[${mark}]`,
  '[type="password" i]',
  '[data-rr-is-password]',
  '[autocomplete*="password" i]',
  '[autocomplete*="cc-" i]',
  '[autocomplete="one-time-code" i]',
  ...secretNames.flatMap(name => ['name', 'id'].map(attribute => `input[${attribute}*="${name}" i]`)),
  ...frames,
];

export const typedText = ['textarea', '[contenteditable]:not([contenteditable="false" i])', '[role="textbox" i]', '[role="combobox" i]', `[${maskMark}]`].join();

export const selectorOf = (chosen: string): string | undefined => {
  const selector = always.join();
  try {
    document.createDocumentFragment().querySelector(chosen || '*');
    return chosen ? `${selector},${chosen}` : selector;
  } catch {
    return undefined;
  }
};
