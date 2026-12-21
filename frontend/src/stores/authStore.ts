import { create } from 'zustand';
import axios from 'axios';
import { API_BASE_URL } from '@/lib/axios';
import type { AuthResponse } from '../types';

interface AuthState {
  userId: string | null;
  userName: string | null;
  userEmail: string | null;
  /** Kept only in memory: a reload gets a new one from the HttpOnly refresh cookie (see restoreSession). */
  accessToken: string | null;
  isAuthenticated: boolean;
  /** False until the app asked the API whether the refresh cookie still holds a session. */
  sessionChecked: boolean;
  login: (data: AuthResponse) => void;
  setAccessToken: (token: string) => void;
  setUserName: (name: string) => void;
  logout: () => void;
  restoreSession: () => Promise<void>;
}

// Earlier versions persisted the access token in localStorage; drop that copy so it cannot be read.
localStorage.removeItem('operix-auth');

/**
 * Only says "someone signed in on this browser": no token, no user data. Without it there is
 * no refresh cookie to try, so public pages skip the refresh call (and its 401 in the console).
 */
export const SIGNED_IN_MARKER = 'operix-signed-in';

const signedOut = { userId: null, userName: null, userEmail: null, accessToken: null, isAuthenticated: false };

export const useAuthStore = create<AuthState>()((set) => ({
  ...signedOut,
  sessionChecked: false,
  login: (data) => {
    localStorage.setItem(SIGNED_IN_MARKER, '1');
    set({
      userId: data.userId,
      userName: data.userName,
      userEmail: data.userEmail,
      accessToken: data.accessToken,
      isAuthenticated: true,
      sessionChecked: true,
    });
  },
  setAccessToken: (token) => set({ accessToken: token }),
  setUserName: (name) => set({ userName: name }),
  logout: () => {
    localStorage.removeItem(SIGNED_IN_MARKER);
    set(signedOut);
  },
  restoreSession: async () => {
    if (!localStorage.getItem(SIGNED_IN_MARKER)) {
      set({ sessionChecked: true });
      return;
    }
    try {
      // Plain axios: this call must not go through the 401 → refresh interceptor.
      const res = await axios.post<{ data: AuthResponse }>(`${API_BASE_URL}/api/auth/refresh`, null, { withCredentials: true });
      useAuthStore.getState().login(res.data.data);
    } catch {
      localStorage.removeItem(SIGNED_IN_MARKER);
      set({ ...signedOut, sessionChecked: true });
    }
  },
}));
