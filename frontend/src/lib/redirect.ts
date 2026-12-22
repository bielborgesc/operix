import { AUTH_PATHS } from '@/lib/auth-paths';

/**
 * Returns `value` only when it is a path inside this app ("/invite?token=..."),
 * so a crafted `?next=` link can never send the user to another site.
 */
export function safeNextPath(value: string | null): string | null {
  if (!value || !value.startsWith('/') || value.startsWith('//') || value.startsWith('/\\')) return null;
  return value;
}

/** Builds "/login?next=..." (or "/cadastro?next=...") to come back after signing in. */
export function loginPathFor(next: string, view: 'login' | 'register' = 'login'): string {
  const params = new URLSearchParams({ next });
  return `${AUTH_PATHS[view]}?${params.toString()}`;
}
