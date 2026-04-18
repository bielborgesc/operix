import { createContext, useContext, useState, type ReactNode } from 'react';
import { users, companies, memberships, currentUserId, type User, type Company, type Membership, type Role } from './dummy-data';

interface AppContextType {
  currentUser: User;
  currentCompany: Company;
  userCompanies: (Company & { role: Role })[];
  companyMembers: (Membership & { user: User })[];
  switchCompany: (companyId: string) => void;
}

const AppContext = createContext<AppContextType | null>(null);

export function AppProvider({ children }: { children: ReactNode }) {
  const currentUser = users.find(u => u.id === currentUserId)!;
  const userMemberships = memberships.filter(m => m.userId === currentUserId);
  const userCompanies = userMemberships.map(m => {
    const company = companies.find(c => c.id === m.companyId)!;
    return { ...company, role: m.role };
  });

  const [currentCompanyId, setCurrentCompanyId] = useState(userCompanies[0]?.id || 'c1');
  const currentCompany = companies.find(c => c.id === currentCompanyId)!;

  const companyMembers = memberships
    .filter(m => m.companyId === currentCompanyId)
    .map(m => ({ ...m, user: users.find(u => u.id === m.userId)! }));

  const switchCompany = (companyId: string) => setCurrentCompanyId(companyId);

  return (
    <AppContext.Provider value={{ currentUser, currentCompany, userCompanies, companyMembers, switchCompany }}>
      {children}
    </AppContext.Provider>
  );
}

export function useApp() {
  const ctx = useContext(AppContext);
  if (!ctx) throw new Error('useApp must be inside AppProvider');
  return ctx;
}
