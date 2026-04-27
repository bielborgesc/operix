import "@testing-library/jest-dom";
import { server } from './server';
import { beforeAll, afterEach, afterAll } from 'vitest';
import { configureInterceptors } from '@/lib/axios';
import { useAuthStore } from '@/stores/authStore';
import { useCompanyStore } from '@/stores/companyStore';

configureInterceptors({
  getAccessToken: () => useAuthStore.getState().accessToken,
  getCompanyId: () => useCompanyStore.getState().companyId,
  onAccessTokenRefreshed: (token) => useAuthStore.getState().setAccessToken(token),
  onLogout: () => {},
});

beforeAll(() => server.listen({ onUnhandledRequest: 'warn' }));
afterEach(() => server.resetHandlers());
afterAll(() => server.close());

global.ResizeObserver = class ResizeObserver {
  observe() {}
  unobserve() {}
  disconnect() {}
};

Object.defineProperty(window, "matchMedia", {
  writable: true,
  value: (query: string) => ({
    matches: false,
    media: query,
    onchange: null,
    addListener: () => {},
    removeListener: () => {},
    addEventListener: () => {},
    removeEventListener: () => {},
    dispatchEvent: () => {},
  }),
});
