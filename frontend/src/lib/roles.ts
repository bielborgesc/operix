import type { CompanyRole } from '@/types';

export const ROLE_LABELS: Record<CompanyRole, string> = {
  Owner: 'Proprietário',
  Partner: 'Sócio',
  Manager: 'Gerente',
  Technician: 'Técnico',
};
