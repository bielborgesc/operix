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

globalThis.ResizeObserver = class ResizeObserver {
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

// Radix Select relies on these browser APIs, which jsdom does not implement.
Element.prototype.scrollIntoView = () => {};
Element.prototype.hasPointerCapture = () => false;
Element.prototype.releasePointerCapture = () => {};
