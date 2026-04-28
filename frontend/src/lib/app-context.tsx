import { createContext, useContext, useEffect, useState, type ReactNode } from 'react';
import api, { configureInterceptors } from './axios';
import { useAuthStore } from '../stores/authStore';
import { useCompanyStore } from '../stores/companyStore';
import type { Company, CompanyRole, Member } from '../types';

interface UserCompanyData {
  company: Company;
  role: CompanyRole;
}

interface AppContextType {
  userCompanies: UserCompanyData[];
  isLoadingCompanies: boolean;
  refreshCompanies: () => Promise<void>;
}

const AppContext = createContext<AppContextType | null>(null);

export function AppProvider({ children }: { children: ReactNode }) {
  const auth = useAuthStore();
  const companyStore = useCompanyStore();
  const [userCompanies, setUserCompanies] = useState<UserCompanyData[]>([]);
  const [isLoadingCompanies, setIsLoadingCompanies] = useState(true);

  useEffect(() => {
    configureInterceptors({
      getAccessToken: () => useAuthStore.getState().accessToken,
      getCompanyId: () => useCompanyStore.getState().companyId,
      onAccessTokenRefreshed: (token) => useAuthStore.getState().setAccessToken(token),
      onLogout: () => {
        useAuthStore.getState().logout();
        useCompanyStore.getState().clearCompany();
      },
    });
  }, []);

  const fetchCompanies = async () => {
    if (!useAuthStore.getState().isAuthenticated) return;
    const res = await api.get<{ success: boolean; data: Array<{ company: Company; role: CompanyRole }> }>('/api/companies');
    const list = res.data.data;
    setUserCompanies(list);
    const currentId = useCompanyStore.getState().companyId;
    if (list.length > 0 && !currentId) {
      companyStore.setCompany({ ...list[0].company, role: list[0].role });
    } else if (list.length > 0 && currentId) {
      const existing = list.find((c) => c.company.id === currentId);
      companyStore.setCompany(existing
        ? { ...existing.company, role: existing.role }
        : { ...list[0].company, role: list[0].role });
    }
  };

  useEffect(() => {
    if (!auth.isAuthenticated) {
      setUserCompanies([]);
      setIsLoadingCompanies(false);
      return;
    }
    fetchCompanies().finally(() => setIsLoadingCompanies(false));
  }, [auth.isAuthenticated]);

  return (
    <AppContext.Provider value={{ userCompanies, isLoadingCompanies, refreshCompanies: fetchCompanies }}>
      {children}
    </AppContext.Provider>
  );
}

export function useApp() {
  const ctx = useContext(AppContext);
  if (!ctx) throw new Error('useApp must be inside AppProvider');
  return ctx;
}

export function getInitials(name: string) {
  return name
    .split(' ')
    .slice(0, 2)
    .map((w) => w[0])
    .join('')
    .toUpperCase();
}
