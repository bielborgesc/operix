import { create } from 'zustand';
import { persist } from 'zustand/middleware';
import type { Company, CompanyRole } from '../types';

interface CompanyState {
  company: (Company & { role: CompanyRole }) | null;
  companyId: string | null;
  setCompany: (company: Company & { role: CompanyRole }) => void;
  clearCompany: () => void;
}

export const useCompanyStore = create<CompanyState>()(
  persist(
    (set) => ({
      company: null,
      companyId: null,
      setCompany: (company) => set({ company, companyId: company.id }),
      clearCompany: () => set({ company: null, companyId: null }),
    }),
    { name: 'operix-company' },
  ),
);
