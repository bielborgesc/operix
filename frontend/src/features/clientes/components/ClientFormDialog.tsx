import { useEffect, useState } from 'react';
import { useForm, type FieldPath } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';
import { toast } from 'sonner';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Textarea } from '@/components/ui/textarea';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { Dialog, DialogContent, DialogDescription, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import Field from '@/components/Field';
import api from '@/lib/axios';
import { getApiErrorMessage, getApiFieldErrors } from '@/lib/api-error';
import { fieldErrorProps } from '@/lib/form-field';
import { maskCNPJ, maskCPF, maskPhone, maskZipCode } from '@/lib/masks';
import type { Client, ClientType } from '@/types';
import { CLIENT_API_FIELDS, clientFormSchema, clientToForm, emptyClientForm, type ClientForm } from '../client-form';

interface ClientFormDialogProps {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  /** The client being edited, or null to register a new one. */
  client: Client | null;
  /** Saves the form; a rejected promise keeps the dialog open and shows the API problems. */
  onSave: (form: ClientForm) => Promise<unknown>;
}

interface AddressLookup { street: string; neighborhood: string; city: string; state: string }

/** The one client form, used by the client list and the client page. */
export default function ClientFormDialog({ open, onOpenChange, client, onSave }: ClientFormDialogProps) {
  const { register, handleSubmit, reset, setValue, setError, watch, formState: { errors, isSubmitting } } = useForm<ClientForm>({
    resolver: zodResolver(clientFormSchema),
    defaultValues: emptyClientForm(),
  });
  const [lookingUpZip, setLookingUpZip] = useState(false);

  useEffect(() => {
    if (open) reset(client ? clientToForm(client) : emptyClientForm());
  }, [open, client, reset]);

  const type = watch('type');
  const maskDocument = type === 'Company' ? maskCNPJ : maskCPF;

  /** register() plus a mask applied while typing. */
  const masked = (name: FieldPath<ClientForm>, mask: (value: string) => string) => {
    const field = register(name);
    return {
      ...field,
      onChange: (e: React.ChangeEvent<HTMLInputElement>) => {
        e.target.value = mask(e.target.value);
        return field.onChange(e);
      },
    };
  };

  const fillAddressFromZip = async (zipCode: string) => {
    const digits = zipCode.replace(/\D/g, '');
    if (digits.length !== 8) return;
    setLookingUpZip(true);
    try {
      const res = await api.get<{ data: AddressLookup }>(`/api/clients/address/${digits}`);
      const address = res.data.data;
      setValue('street', address.street);
      setValue('neighborhood', address.neighborhood);
      setValue('city', address.city);
      setValue('state', address.state);
    } catch {
      // Unknown CEP: the user types the address.
    } finally {
      setLookingUpZip(false);
    }
  };

  const submit = handleSubmit(async (form) => {
    try {
      await onSave(form);
    } catch (error) {
      const fieldErrors = Object.entries(getApiFieldErrors(error));
      for (const [apiField, message] of fieldErrors) {
        const field = CLIENT_API_FIELDS[apiField];
        if (field) setError(field, { message }, { shouldFocus: true });
      }
      if (fieldErrors.length === 0) toast.error(getApiErrorMessage(error, 'Não foi possível salvar o cliente.'));
    }
  });

  const zipField = register('zipCode');
  const input = (name: FieldPath<ClientForm>) => ({ id: `client-${name}`, ...fieldErrorProps(`client-${name}`, errors[name]?.message) });

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="max-h-[90vh] overflow-y-auto sm:max-w-lg">
        <DialogHeader>
          <DialogTitle>{client ? 'Editar cliente' : 'Novo cliente'}</DialogTitle>
          <DialogDescription>Só o nome é obrigatório.</DialogDescription>
        </DialogHeader>
        <form onSubmit={submit} noValidate className="space-y-4">
          <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
            <Field id="client-name" label="Nome completo *" error={errors.name?.message} className="sm:col-span-2">
              <Input {...input('name')} placeholder="Nome do cliente" autoComplete="off" {...register('name')} />
            </Field>
            <Field id="client-type" label="Tipo">
              <Select value={type} onValueChange={(v) => setValue('type', v as ClientType, { shouldValidate: !!errors.document })}>
                <SelectTrigger id="client-type"><SelectValue /></SelectTrigger>
                <SelectContent>
                  <SelectItem value="Individual">Pessoa Física</SelectItem>
                  <SelectItem value="Company">Pessoa Jurídica</SelectItem>
                </SelectContent>
              </Select>
            </Field>
            <Field id="client-document" label={type === 'Company' ? 'CNPJ' : 'CPF'} error={errors.document?.message}>
              <Input {...input('document')} inputMode="numeric" autoComplete="off"
                placeholder={type === 'Company' ? '00.000.000/0000-00' : '000.000.000-00'} {...masked('document', maskDocument)} />
            </Field>
            <Field id="client-phone" label="Telefone" error={errors.phone?.message}>
              <Input {...input('phone')} type="tel" inputMode="tel" autoComplete="off" placeholder="(00) 00000-0000" {...masked('phone', maskPhone)} />
            </Field>
            <Field id="client-email" label="E-mail" error={errors.email?.message}>
              <Input {...input('email')} type="email" inputMode="email" autoComplete="off" autoCapitalize="none" spellCheck={false}
                placeholder="cliente@exemplo.com" {...register('email')} />
            </Field>
          </div>

          <fieldset className="border-t pt-4">
            {/* float makes the legend sit inside the box like a normal heading */}
            <legend className="float-left mb-3 w-full text-sm font-medium text-foreground">Endereço</legend>
            <div className="clear-both grid grid-cols-2 gap-3">
              <Field id="client-zipCode" label="CEP" error={errors.zipCode?.message} hint={lookingUpZip ? 'Buscando endereço...' : undefined}>
                <Input {...input('zipCode')} inputMode="numeric" autoComplete="off" placeholder="00000-000"
                  {...zipField}
                  onChange={(e) => { e.target.value = maskZipCode(e.target.value); return zipField.onChange(e); }}
                  onBlur={(e) => { void fillAddressFromZip(e.target.value); return zipField.onBlur(e); }} />
              </Field>
              <Field id="client-number" label="Número" error={errors.number?.message}>
                <Input {...input('number')} placeholder="Nº" autoComplete="off" {...register('number')} />
              </Field>
              <Field id="client-street" label="Logradouro" error={errors.street?.message} className="col-span-2">
                <Input {...input('street')} placeholder="Rua / Av." autoComplete="off" {...register('street')} />
              </Field>
              <Field id="client-complement" label="Complemento" error={errors.complement?.message}>
                <Input {...input('complement')} placeholder="Apto, bloco..." autoComplete="off" {...register('complement')} />
              </Field>
              <Field id="client-neighborhood" label="Bairro" error={errors.neighborhood?.message}>
                <Input {...input('neighborhood')} autoComplete="off" {...register('neighborhood')} />
              </Field>
              <Field id="client-city" label="Cidade" error={errors.city?.message}>
                <Input {...input('city')} autoComplete="off" {...register('city')} />
              </Field>
              <Field id="client-state" label="Estado" error={errors.state?.message}>
                <Input {...input('state')} placeholder="SP" maxLength={2} autoComplete="off" className="uppercase" {...register('state')} />
              </Field>
            </div>
          </fieldset>

          <Field id="client-notes" label="Observações" error={errors.notes?.message}>
            <Textarea id="client-notes" placeholder="Opcional..." rows={3} {...register('notes')} />
          </Field>

          <Button type="submit" className="w-full" disabled={isSubmitting}>
            {isSubmitting ? 'Salvando...' : client ? 'Salvar alterações' : 'Cadastrar cliente'}
          </Button>
        </form>
      </DialogContent>
    </Dialog>
  );
}
