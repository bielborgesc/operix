import { createContext, useCallback, useContext, useEffect, useState, type ReactNode } from 'react';
import api, { configureInterceptors } from './axios';
import { useAuthStore } from '../stores/authStore';
import { useCompanyStore } from '../stores/companyStore';
import type { UserCompany } from '../types';

interface AppContextType {
  userCompanies: UserCompany[];
  /** True once the company list was fetched successfully for the current session. */
  companiesLoaded: boolean;
  refreshCompanies: () => Promise<UserCompany[]>;
}

const AppContext = createContext<AppContextType | null>(null);

configureInterceptors({
  getAccessToken: () => useAuthStore.getState().accessToken,
  getCompanyId: () => useCompanyStore.getState().companyId,
  onAccessTokenRefreshed: (token) => useAuthStore.getState().setAccessToken(token),
  onLogout: () => {
    useAuthStore.getState().logout();
    useCompanyStore.getState().clearCompany();
  },
});

/** Keeps the selected company valid: the stored one if the user still belongs to it, else the first. */
function syncSelectedCompany(list: UserCompany[]) {
  const { companyId, setCompany, clearCompany } = useCompanyStore.getState();
  if (list.length === 0) {
    clearCompany();
    return;
  }
  const current = list.find((c) => c.company.id === companyId) ?? list[0];
  setCompany({ ...current.company, role: current.role });
}

export function AppProvider({ children }: { children: ReactNode }) {
  const isAuthenticated = useAuthStore((s) => s.isAuthenticated);
  const [userCompanies, setUserCompanies] = useState<UserCompany[]>([]);
  const [companiesLoaded, setCompaniesLoaded] = useState(false);

  const refreshCompanies = useCallback(async () => {
    const res = await api.get<{ data: UserCompany[] }>('/api/companies');
    const list = res.data.data;
    setUserCompanies(list);
    syncSelectedCompany(list);
    setCompaniesLoaded(true);
    return list;
  }, []);

  useEffect(() => {
    setUserCompanies([]);
    setCompaniesLoaded(false);
    if (!isAuthenticated) return;
    // A failure here leaves companiesLoaded false; pages show their own errors.
    refreshCompanies().catch(() => undefined);
  }, [isAuthenticated, refreshCompanies]);

  return (
    <AppContext.Provider value={{ userCompanies, companiesLoaded, refreshCompanies }}>
      {children}
    </AppContext.Provider>
  );
}

// eslint-disable-next-line react-refresh/only-export-components -- hook belongs with its provider
export function useApp() {
  const ctx = useContext(AppContext);
  if (!ctx) throw new Error('useApp must be inside AppProvider');
  return ctx;
}
