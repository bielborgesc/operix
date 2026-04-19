import { useCompanyStore } from '@/stores/companyStore';

export function usePermissions() {
  const role = useCompanyStore((s) => s.company?.role ?? 'Technician');

  const isOwner = role === 'Owner';
  const isPartner = role === 'Partner';
  const isManager = role === 'Manager';
  const isTechnician = role === 'Technician';

  const canManageCompany = isOwner || isPartner;
  const canManageMembers = isOwner;

  return {
    role,
    canViewAllOS: !isTechnician,
    canDeleteOS: isOwner || isPartner,
    canViewQuotes: !isTechnician,
    canViewFinancial: !isTechnician,
    canViewClients: !isTechnician,
    canManageCompany,
    canManageMembers,
  };
}
