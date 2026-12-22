import { describe, it, expect, beforeEach } from 'vitest';
import { SIGNED_IN_MARKER, useAuthStore } from '@/stores/authStore';
import { queryClient } from '@/lib/query-client';
import { http, HttpResponse } from 'msw';
import { server } from './server';
import type { AuthResponse } from '@/types';

const mockAuthResponse: AuthResponse = {
  userId: 'user-1',
  userName: 'João Silva',
  userEmail: 'joao@example.com',
  accessToken: 'token-abc-123',
};

beforeEach(() => {
  useAuthStore.setState({
    userId: null,
    userName: null,
    userEmail: null,
    accessToken: null,
    isAuthenticated: false,
  });
});

describe('authStore — login', () => {
  it('sets user data and marks as authenticated', () => {
    useAuthStore.getState().login(mockAuthResponse);
    const state = useAuthStore.getState();
    expect(state.isAuthenticated).toBe(true);
    expect(state.userId).toBe('user-1');
    expect(state.userName).toBe('João Silva');
    expect(state.userEmail).toBe('joao@example.com');
    expect(state.accessToken).toBe('token-abc-123');
  });
});

describe('authStore — setAccessToken', () => {
  it('updates only the access token', () => {
    useAuthStore.getState().login(mockAuthResponse);
    useAuthStore.getState().setAccessToken('new-token-xyz');
    const state = useAuthStore.getState();
    expect(state.accessToken).toBe('new-token-xyz');
    expect(state.isAuthenticated).toBe(true);
    expect(state.userId).toBe('user-1');
  });
});

describe('authStore — logout', () => {
  it('clears all user data and marks as not authenticated', () => {
    useAuthStore.getState().login(mockAuthResponse);
    useAuthStore.getState().logout();
    const state = useAuthStore.getState();
    expect(state.isAuthenticated).toBe(false);
    expect(state.userId).toBeNull();
    expect(state.userName).toBeNull();
    expect(state.userEmail).toBeNull();
    expect(state.accessToken).toBeNull();
  });
});

describe('authStore — initial state', () => {
  it('starts unauthenticated with null values', () => {
    const state = useAuthStore.getState();
    expect(state.isAuthenticated).toBe(false);
    expect(state.userId).toBeNull();
    expect(state.accessToken).toBeNull();
  });
});

describe('authStore — sessão', () => {
  it('não guarda o token no localStorage, só o marcador de login', () => {
    useAuthStore.getState().login({ accessToken: 'tok', userId: 'u1', userName: 'Ana', userEmail: 'ana@example.com' });
    expect(JSON.stringify({ ...localStorage })).not.toContain('tok');
    expect(JSON.stringify({ ...localStorage })).not.toContain('ana@example.com');
    expect(localStorage.getItem(SIGNED_IN_MARKER)).toBe('1');

    useAuthStore.getState().logout();
    expect(localStorage.getItem(SIGNED_IN_MARKER)).toBeNull();
  });

  it('sem marcador de login, não chama o refresh', async () => {
    localStorage.removeItem(SIGNED_IN_MARKER);
    useAuthStore.setState({ sessionChecked: false });
    let refreshCalls = 0;
    server.use(http.post('http://localhost:5239/api/auth/refresh', () => {
      refreshCalls += 1;
      return HttpResponse.json({ success: false }, { status: 401 });
    }));

    await useAuthStore.getState().restoreSession();

    expect(refreshCalls).toBe(0);
    expect(useAuthStore.getState()).toMatchObject({ isAuthenticated: false, sessionChecked: true });
  });

  it('limpa o cache de consultas quando a sessão termina', () => {
    useAuthStore.getState().login(mockAuthResponse);
    queryClient.setQueryData(['clients'], ['dado da conta anterior']);

    useAuthStore.getState().logout();

    expect(queryClient.getQueryData(['clients'])).toBeUndefined();
  });

  it('recupera a sessão pelo cookie de refresh ao recarregar', async () => {
    localStorage.setItem(SIGNED_IN_MARKER, '1');
    useAuthStore.setState({ accessToken: null, isAuthenticated: false, sessionChecked: false });
    server.use(http.post('http://localhost:5239/api/auth/refresh', () =>
      HttpResponse.json({ success: true, data: { accessToken: 'novo', userId: 'u1', userName: 'Ana', userEmail: 'ana@example.com' } })));

    await useAuthStore.getState().restoreSession();

    expect(useAuthStore.getState()).toMatchObject({ isAuthenticated: true, accessToken: 'novo', sessionChecked: true });
  });

  it('sem cookie válido, termina a verificação sem sessão e apaga o marcador', async () => {
    localStorage.setItem(SIGNED_IN_MARKER, '1');
    useAuthStore.setState({ sessionChecked: false });
    server.use(http.post('http://localhost:5239/api/auth/refresh', () => HttpResponse.json({ success: false }, { status: 401 })));

    await useAuthStore.getState().restoreSession();

    expect(useAuthStore.getState()).toMatchObject({ isAuthenticated: false, sessionChecked: true });
    expect(localStorage.getItem(SIGNED_IN_MARKER)).toBeNull();
  });
});
