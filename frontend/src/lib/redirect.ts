/**
 * Returns `value` only when it is a path inside this app ("/invite?token=..."),
 * so a crafted `?next=` link can never send the user to another site.
 */
export function safeNextPath(value: string | null): string | null {
  if (!value || !value.startsWith('/') || value.startsWith('//') || value.startsWith('/\\')) return null;
  return value;
}

/** Builds "/login?next=..." (and an optional starting view) to come back after signing in. */
export function loginPathFor(next: string, view?: 'register'): string {
  const params = new URLSearchParams({ next });
  if (view) params.set('view', view);
  return `/login?${params.toString()}`;
}
