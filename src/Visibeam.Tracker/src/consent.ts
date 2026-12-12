import { apiName } from './settings';
import type { Settings } from './types';

type PrivacyNavigator = Navigator & { globalPrivacyControl?: boolean };

const hasOptedOut = (): boolean => {
  try {
    return localStorage.getItem(`${apiName}.off`) !== null;
  } catch {
    return false;
  }
};

const asksNotToBeTracked = (): boolean => {
  const { doNotTrack, globalPrivacyControl } = navigator as PrivacyNavigator;
  return doNotTrack === '1' || doNotTrack === 'yes' || globalPrivacyControl === true;
};

export const mayTrack = (settings: Settings): boolean =>
  !!settings.site &&
  !hasOptedOut() &&
  (!settings.domains.length || settings.domains.includes(location.hostname)) &&
  !(settings.respectDoNotTrack && asksNotToBeTracked());
