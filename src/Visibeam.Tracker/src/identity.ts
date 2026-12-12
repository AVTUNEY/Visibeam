export const newId = (): string => {
  if (crypto.randomUUID) {
    return crypto.randomUUID();
  }

  const bytes = crypto.getRandomValues(new Uint8Array(16));
  bytes[6] = (bytes[6] & 15) | 64;
  bytes[8] = (bytes[8] & 63) | 128;
  const hex = Array.from(bytes, byte => byte.toString(16).padStart(2, '0')).join('');
  return hex.replace(/(.{8})(.{4})(.{4})(.{4})/, '$1-$2-$3-$4-');
};

const periodLengths: Record<string, number> = { hourly: 13, daily: 10, monthly: 7 };

export const currentSalt = (fixed?: string, rotation?: string): string | undefined =>
  fixed || (rotation && periodLengths[rotation] ? new Date().toISOString().slice(0, periodLengths[rotation]) : undefined);
