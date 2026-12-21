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

const signedOut = { userId: null, userName: null, userEmail: null, accessToken: null, isAuthenticated: false };

export const useAuthStore = create<AuthState>()((set) => ({
  ...signedOut,
  sessionChecked: false,
  login: (data) =>
    set({
      userId: data.userId,
      userName: data.userName,
      userEmail: data.userEmail,
      accessToken: data.accessToken,
      isAuthenticated: true,
      sessionChecked: true,
    }),
  setAccessToken: (token) => set({ accessToken: token }),
  setUserName: (name) => set({ userName: name }),
  logout: () => set(signedOut),
  restoreSession: async () => {
    try {
      // Plain axios: this call must not go through the 401 → refresh interceptor.
      const res = await axios.post<{ data: AuthResponse }>(`${API_BASE_URL}/api/auth/refresh`, null, { withCredentials: true });
      useAuthStore.getState().login(res.data.data);
    } catch {
      set({ ...signedOut, sessionChecked: true });
    }
  },
}));
