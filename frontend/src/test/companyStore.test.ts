import { describe, it, expect, beforeEach } from 'vitest';
import { useCompanyStore } from '@/stores/companyStore';
import type { Company, CompanyRole } from '@/types';

const mockCompany: Company & { role: CompanyRole } = {
  id: 'company-1',
  name: 'Assistência do João',
  segment: 'Assistência técnica',
  phone: '11999999999',
  createdAt: '2026-01-01T00:00:00Z',
  role: 'Owner',
};

beforeEach(() => {
  useCompanyStore.setState({ company: null, companyId: null });
});

describe('companyStore — setCompany', () => {
  it('sets company and companyId', () => {
    useCompanyStore.getState().setCompany(mockCompany);
    const state = useCompanyStore.getState();
    expect(state.company).toEqual(mockCompany);
    expect(state.companyId).toBe('company-1');
  });

  it('stores the role alongside company data', () => {
    useCompanyStore.getState().setCompany({ ...mockCompany, role: 'Manager' });
    expect(useCompanyStore.getState().company?.role).toBe('Manager');
  });

  it('replaces previous company on second call', () => {
    useCompanyStore.getState().setCompany(mockCompany);
    const other: Company & { role: CompanyRole } = { ...mockCompany, id: 'company-2', name: 'Outra empresa', role: 'Technician' };
    useCompanyStore.getState().setCompany(other);
    const state = useCompanyStore.getState();
    expect(state.companyId).toBe('company-2');
    expect(state.company?.name).toBe('Outra empresa');
  });
});

describe('companyStore — clearCompany', () => {
  it('resets company and companyId to null', () => {
    useCompanyStore.getState().setCompany(mockCompany);
    useCompanyStore.getState().clearCompany();
    const state = useCompanyStore.getState();
    expect(state.company).toBeNull();
    expect(state.companyId).toBeNull();
  });
});

describe('companyStore — initial state', () => {
  it('starts with no company selected', () => {
    const state = useCompanyStore.getState();
    expect(state.company).toBeNull();
    expect(state.companyId).toBeNull();
  });
});
