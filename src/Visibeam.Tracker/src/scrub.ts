const hidden = '[hidden]';

const rules: [RegExp, string | ((...found: string[]) => string)][] = [
  [/([?&#;][^\s=&?#;"'<>()]{1,100}=)[^\s&"'<>()]*?((?::\d{1,9}){0,2})(?=[\s&"'<>()]|$)/g, `$1${hidden}$2`],
  [/:\/\/[^\s/@"'<>]{1,200}@/g, `://${hidden}@`],
  [/\b(bearer|basic)\s{1,3}[\w.~+/=-]{6,}/gi, `$1 ${hidden}`],
  [
    /((?:password|passwd|pwd|passphrase|secret|token|authorization|api[_-]?key|access[_-]?key|private[_-]?key|session[_-]?id|cookie|credentials?)["']?\s{0,3}[:=]\s{0,3})(?!\[hidden\]|bearer|basic)(?:"[^"]{0,2000}"|'[^']{0,2000}'|[^\s,;&)}\]"']+)/gi,
    `$1${hidden}`,
  ],
  [/[\w.+%-]{1,64}@[\w-]{1,63}(?:\.[\w-]{1,63}){1,5}/g, '[email]'],
  [/\beyJ[\w-]{5,}\.[\w-]{5,}(?:\.[\w-]*)?/g, '[token]'],
  [/\b(?:sk|pk|rk|gh[opsu]|github_pat|xox[abprs]|glpat|AKIA|ASIA|AIza|ya29)[\w.-]{12,}/g, '[token]'],
  [/\b(?=[A-Za-z_-]{0,64}\d)[A-Za-z0-9_-]{32,}/g, '[token]'],
  [/\b\d(?:[ -]?\d){13,18}\b/g, '[number]'],
];

const secretName = /password|passwd|pwd|passphrase|secret|token|auth|cookie|session|email|phone|card|iban|credential|api.?key/i;

export const scrub = (value: unknown, limit: number): string => {
  const text = String(value ?? '');
  const whole = text.length > limit ? text.slice(0, limit).replace(/\S+$/, '') || hidden : text;
  return rules.reduce((clean, [pattern, replacement]) => clean.replace(pattern, replacement as string), whole).slice(0, limit);
};

export const isSecretName = (name: string): boolean => secretName.test(name);
