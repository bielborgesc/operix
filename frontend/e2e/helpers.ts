import type { Page } from '@playwright/test';

// Must match the API URL the app is built with (VITE_API_URL, default in src/lib/axios.ts).
const BASE = process.env.VITE_API_URL ?? 'http://localhost:5239';

/**
 * Stands in for the HttpOnly refresh cookie. The access token lives only in memory, so every
 * `page.goto` reloads the app and it asks /api/auth/refresh for the session: signed out until
 * the test logs in, signed in afterwards.
 */
export async function mockSession(page: Page, user = { userId: 'u1', userName: 'João', userEmail: 'joao@example.com' }) {
  let signedIn = false;
  page.on('request', (request) => {
    if (request.url().endsWith('/api/auth/login') && request.method() === 'POST') signedIn = true;
  });
  await page.route(`${BASE}/api/auth/refresh`, (route) =>
    signedIn
      ? route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify({ success: true, data: { ...user, accessToken: 'tok' } }) })
      : route.fulfill({ status: 401, contentType: 'application/json', body: JSON.stringify({ success: false }) }));
}
