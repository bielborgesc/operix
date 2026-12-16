import { create } from 'zustand';
import { persist } from 'zustand/middleware';
import type { AuthResponse } from '../types';

interface AuthState {
  userId: string | null;
  userName: string | null;
  userEmail: string | null;
  accessToken: string | null;
  isAuthenticated: boolean;
  login: (data: AuthResponse) => void;
  setAccessToken: (token: string) => void;
  setUserName: (name: string) => void;
  logout: () => void;
}

export const useAuthStore = create<AuthState>()(
  persist(
    (set) => ({
      userId: null,
      userName: null,
      userEmail: null,
      accessToken: null,
      isAuthenticated: false,
      login: (data) =>
        set({
          userId: data.userId,
          userName: data.userName,
          userEmail: data.userEmail,
          accessToken: data.accessToken,
          isAuthenticated: true,
        }),
      setAccessToken: (token) => set({ accessToken: token }),
      setUserName: (name) => set({ userName: name }),
      logout: () =>
        set({ userId: null, userName: null, userEmail: null, accessToken: null, isAuthenticated: false }),
    }),
    { name: 'operix-auth' },
  ),
);
