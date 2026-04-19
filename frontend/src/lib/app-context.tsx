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
      getRefreshToken: () => useAuthStore.getState().refreshToken,
      getCompanyId: () => useCompanyStore.getState().companyId,
      onTokensRefreshed: (access, refresh) => useAuthStore.getState().setTokens(access, refresh),
      onLogout: () => {
        useAuthStore.getState().logout();
        useCompanyStore.getState().clearCompany();
      },
    });
  }, []);

  useEffect(() => {
    if (!auth.isAuthenticated) {
      setUserCompanies([]);
      setIsLoadingCompanies(false);
      return;
    }

    api.get<{ success: boolean; data: Array<{ company: Company; role: CompanyRole }> }>('/api/companies')
      .then((res) => {
        const list = res.data.data;
        setUserCompanies(list);
        if (list.length > 0 && !companyStore.companyId) {
          companyStore.setCompany({ ...list[0].company, role: list[0].role });
        } else if (list.length > 0 && companyStore.companyId) {
          const existing = list.find((c) => c.company.id === companyStore.companyId);
          if (existing) {
            companyStore.setCompany({ ...existing.company, role: existing.role });
          } else {
            companyStore.setCompany({ ...list[0].company, role: list[0].role });
          }
        }
      })
      .finally(() => setIsLoadingCompanies(false));
  }, [auth.isAuthenticated]);

  return (
    <AppContext.Provider value={{ userCompanies, isLoadingCompanies }}>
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
