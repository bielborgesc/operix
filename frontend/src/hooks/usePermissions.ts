import { useCompanyStore } from '@/stores/companyStore';

/**
 * What the active role in the selected company may do. Mirrors the backend rules;
 * the backend still enforces them (403), this only hides what would fail.
 */
export function usePermissions() {
  const role = useCompanyStore((s) => s.company?.role ?? 'Technician');
  const businessType = useCompanyStore((s) => s.company?.businessType ?? 'ServiceOnly');

  const isOwner = role === 'Owner';
  const isPartner = role === 'Partner';
  const isTechnician = role === 'Technician';
  const canManageRecords = !isTechnician;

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
    // Stock and PDV exist only for companies that sell products (the API answers 403 otherwise).
    canUseProducts: businessType === 'ProductOnly' || businessType === 'Both',
    // Deleting stock records and cancelling sales erase history or revenue: management only.
    canDeleteProducts: canManageRecords,
    canCancelSales: canManageRecords,
    // Cost prices and cash totals are management information; technicians only sell.
    canViewCosts: canManageRecords,
    canManageCash: canManageRecords,
  };
}
