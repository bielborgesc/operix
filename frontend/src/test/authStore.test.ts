import { describe, it, expect, beforeEach } from 'vitest';
import { useAuthStore } from '@/stores/authStore';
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
