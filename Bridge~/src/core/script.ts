const pending = new Map<string, Promise<void>>();
const PollMilliseconds = 50;
const GlobalTimeoutMilliseconds = 15000;
const FailedAttribute = "data-failed";

export function loadScript(url: string, attributes: Record<string, string> = {}): Promise<void> {
  const existing = pending.get(url);

  if (existing !== undefined) {
    return existing;
  }

  const promise = new Promise<void>((resolve, reject) => {
    const script = document.createElement("script");
    script.src = url;
    script.async = true;
    Object.keys(attributes).forEach((name) => script.setAttribute(name, attributes[name]));
    script.onload = () => resolve();
    script.onerror = () => reject(new Error(`Failed to load ${url}`));
    document.head.appendChild(script);
  });

  pending.set(url, promise);
  return promise;
}

export function loadGlobal<T>(url: string, read: () => T | undefined): Promise<T> {
  const ready = read();

  if (ready !== undefined) {
    return Promise.resolve(ready);
  }

  const tag = document.querySelector(`script[src="${url}"]`);
  const loading = tag === null ? loadScript(url) : Promise.resolve();

  return loading.then(() => new Promise<T>((resolve, reject) => {
    const started = Date.now();

    const poll = (): void => {
      const value = read();

      if (value !== undefined) {
        resolve(value);
        return;
      }

      if ((tag !== null && tag.hasAttribute(FailedAttribute)) || Date.now() - started > GlobalTimeoutMilliseconds) {
        reject(new Error(`Failed to load ${url}`));
        return;
      }

      window.setTimeout(poll, PollMilliseconds);
    };

    poll();
  }));
}
