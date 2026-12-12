import type { BeforeSend, Settings } from './types';

const globalName = '__GLOBAL__';
const collectPath = '__PATH__';

export const apiName = globalName;

export const readSettings = (script: HTMLScriptElement | null): Settings & { visitor?: string } => {
  const page = window as unknown as Record<string, Record<string, unknown> | undefined>;
  const shared = page[`${globalName}Config`] || {};
  const read = (name: string): string | undefined => {
    const attribute = script?.getAttribute(`data-${name.replace(/[A-Z]/g, letter => `-${letter.toLowerCase()}`)}`);
    const value = attribute ?? shared[name];
    return value == null || typeof value === 'function' ? undefined : String(value);
  };
  const isOff = (name: string) => read(name) === 'false';
  const isOn = (name: string) => read(name) === 'true';
  const host = read('host') || (script?.src ? new URL(script.src).origin : '');
  const beforeSend = (): BeforeSend | undefined => {
    const name = read('beforeSend');
    const hook = name ? (page as Record<string, unknown>)[name] : shared.beforeSend;
    return typeof hook === 'function' ? (hook as BeforeSend) : undefined;
  };

  return {
    site: read('site') || '',
    endpoint: host.replace(/\/$/, '') + collectPath,
    tag: read('tag'),
    visitor: read('visitor'),
    salt: read('salt'),
    saltRotation: read('saltRotation'),
    domains: (read('domains') || '').split(',').map(name => name.trim()).filter(Boolean),
    auto: !isOff('auto'),
    views: !isOff('views'),
    respectDoNotTrack: isOn('doNotTrack'),
    dropQuery: isOn('dropQuery'),
    dropHash: isOn('dropHash'),
    credentials: (read('credentials') || 'omit') as RequestCredentials,
    beforeSend,
    vitals: isOn('vitals'),
    errors: isOn('errors'),
    release: read('release'),
    environment: read('environment'),
  };
};
