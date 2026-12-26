const SAFE_PATH = /^\/(?!\/)/;

export function safeReturnUrl(value: string | null | undefined, fallback = '/chat'): string {
  if (!value) return fallback;

  return SAFE_PATH.test(value) && !value.includes('\\') ? value : fallback;
}
