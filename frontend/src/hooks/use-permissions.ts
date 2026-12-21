import { useCompanyStore } from '@/stores/companyStore';

/**
 * What the active role in the selected company may do. Mirrors the backend rules;
 * the backend still enforces them (403), this only hides what would fail.
 */
export function usePermissions() {
  const role = useCompanyStore((s) => s.company?.role ?? 'Technician');

  const isOwner = role === 'Owner';
  const isPartner = role === 'Partner';
  const isTechnician = role === 'Technician';

  return {
    role,
    canDeleteOS: isOwner || isPartner,
    canViewQuotes: !isTechnician,
    canViewFinancial: !isTechnician,
    // Technicians read clients (to open service orders) but do not change them.
    canViewClients: true,
    canEditClients: !isTechnician,
    canManageCompany: isOwner || isPartner,
    canManageMembers: isOwner,
  };
}
