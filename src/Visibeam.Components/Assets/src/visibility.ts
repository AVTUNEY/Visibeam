interface Listener {
  invokeMethodAsync: (name: string, isVisible: boolean) => Promise<void>;
}

export const watch = (listener: Listener) => {
  const tell = () => void listener.invokeMethodAsync('ReportAsync', document.visibilityState === 'visible');
  document.addEventListener('visibilitychange', tell);
  if (document.visibilityState !== 'visible') {
    tell();
  }

  return { dispose: () => document.removeEventListener('visibilitychange', tell) };
};
