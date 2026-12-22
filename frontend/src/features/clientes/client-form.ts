import { z } from 'zod';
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

const isEmail = (value: string) => z.email().safeParse(value).success;

/** Only the name is required; CPF/CNPJ and e-mail are checked when filled in. */
export const clientFormSchema = z
  .object({
    name: z.string().trim().min(1, 'Informe o nome do cliente.'),
    type: z.enum(['Individual', 'Company']),
    document: z.string(),
    phone: z.string(),
    email: z.string().trim().refine((value) => value === '' || isEmail(value), 'Digite um e-mail válido.'),
    zipCode: z.string().refine((value) => [0, 8].includes(value.replace(/\D/g, '').length), 'O CEP tem 8 números.'),
    street: z.string(),
    number: z.string(),
    complement: z.string(),
    neighborhood: z.string(),
    city: z.string(),
    state: z.string(),
    notes: z.string(),
  })
  .superRefine((form, ctx) => {
    if (form.document.replace(/\D/g, '').length === 0) return;
    if (form.type === 'Individual' && !validateCPF(form.document)) ctx.addIssue({ code: 'custom', path: ['document'], message: 'CPF inválido.' });
    if (form.type === 'Company' && !validateCNPJ(form.document)) ctx.addIssue({ code: 'custom', path: ['document'], message: 'CNPJ inválido.' });
  }) satisfies z.ZodType<ClientForm>;

/** Maps the API field names of a 400 to the form fields. */
export const CLIENT_API_FIELDS: Record<string, keyof ClientForm> = {
  name: 'name', document: 'document', phone: 'phone', email: 'email', zipcode: 'zipCode', street: 'street',
  number: 'number', complement: 'complement', neighborhood: 'neighborhood', city: 'city', state: 'state', notes: 'notes',
};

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
