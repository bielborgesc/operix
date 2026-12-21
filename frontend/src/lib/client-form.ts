import { validateCNPJ, validateCPF } from '@/lib/utils';
import type { Client, ClientType, ClientView } from '@/types';

/** Full client (managers) or only the contact (technicians)? Only the full one can be edited. */
export function isFullClient(client: ClientView): client is Client {
  return 'type' in client;
}

/** Client create/edit form, shared by the client list and the client detail page. */
export interface ClientForm {
  name: string;
  type: ClientType;
  document: string;
  phone: string;
  email: string;
  zipCode: string;
  street: string;
  number: string;
  complement: string;
  neighborhood: string;
  city: string;
  state: string;
  notes: string;
}

export const emptyClientForm = (): ClientForm => ({
  name: '', type: 'Individual', document: '', phone: '', email: '',
  zipCode: '', street: '', number: '', complement: '', neighborhood: '', city: '', state: '', notes: '',
});

export function clientToForm(c: Client): ClientForm {
  return {
    name: c.name, type: c.type, document: c.document ?? '', phone: c.phone ?? '', email: c.email ?? '',
    zipCode: c.address?.zipCode ?? '', street: c.address?.street ?? '', number: c.address?.number ?? '',
    complement: c.address?.complement ?? '', neighborhood: c.address?.neighborhood ?? '',
    city: c.address?.city ?? '', state: c.address?.state ?? '', notes: c.notes ?? '',
  };
}

/** Returns the first problem with the form, or null when it can be saved. Only the name is required. */
export function validateClientForm(form: ClientForm): string | null {
  if (!form.name.trim()) return 'Informe o nome do cliente';
  if (form.document.replace(/\D/g, '').length > 0) {
    if (form.type === 'Individual' && !validateCPF(form.document)) return 'CPF inválido';
    if (form.type === 'Company' && !validateCNPJ(form.document)) return 'CNPJ inválido';
  }
  return null;
}

/** Request body for POST/PUT /api/clients: optional fields left blank go as null. */
export function clientFormToRequest(form: ClientForm) {
  const optional = (value: string) => value.trim() || null;
  return {
    name: form.name.trim(),
    type: form.type,
    document: optional(form.document),
    phone: optional(form.phone),
    email: optional(form.email),
    zipCode: optional(form.zipCode),
    street: optional(form.street),
    number: optional(form.number),
    complement: optional(form.complement),
    neighborhood: optional(form.neighborhood),
    city: optional(form.city),
    state: optional(form.state),
    notes: optional(form.notes),
  };
}
