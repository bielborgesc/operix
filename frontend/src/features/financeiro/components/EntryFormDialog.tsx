import { useEffect, useState } from 'react';
import { toast } from 'sonner';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Textarea } from '@/components/ui/textarea';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { Dialog, DialogContent, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import MoneyInput from '@/components/MoneyInput';
import ClientCombobox from '@/components/ClientCombobox';
import { parseMoneyPtBR } from '@/lib/utils';
import { DUE_DATE_MIN, dueDateMax } from '@/lib/date';
import type { FinancialEntry, FinancialEntryType } from '@/types';
import { CATEGORIES, emptyForm, fromEntry, type EntryForm } from '../entry-form';

interface EntryFormDialogProps {
  open: boolean;
  defaultType: FinancialEntryType;
  editEntry: FinancialEntry | null;
  onClose: () => void;
  onSubmit: (body: object) => void;
  isPending: boolean;
}

export default function EntryFormDialog({ open, defaultType, editEntry, onClose, onSubmit, isPending }: EntryFormDialogProps) {
  const [form, setForm] = useState<EntryForm>(emptyForm(defaultType));

  useEffect(() => {
    if (!open) return;
    if (editEntry) setForm(fromEntry(editEntry));
    else setForm(emptyForm(defaultType));
  }, [open, editEntry, defaultType]);

  const set = (field: keyof EntryForm) =>
    (e: React.ChangeEvent<HTMLInputElement | HTMLTextAreaElement>) =>
      setForm((f) => ({ ...f, [field]: e.target.value }));

  const handleSubmit = () => {
    if (!form.description.trim()) { toast.error('Informe a descrição'); return; }
    const amountParsed = parseMoneyPtBR(form.amount);
    if (!form.amount || amountParsed <= 0) { toast.error('Informe o valor'); return; }
    if (!form.dueDate) { toast.error('Informe o vencimento'); return; }
    if (form.dueDate < DUE_DATE_MIN || form.dueDate > dueDateMax()) { toast.error('O vencimento precisa ficar entre 01/01/2000 e 10 anos à frente'); return; }
    if (!form.category) { toast.error('Selecione a categoria'); return; }

    onSubmit({
      type: form.type,
      description: form.description,
      clientId: form.type === 'Receivable' ? form.clientId || null : null,
      supplierName: form.type === 'Payable' ? form.supplierName || null : null,
      amount: amountParsed,
      dueDate: form.dueDate,
      category: form.category,
      notes: form.notes || null,
    });
  };

  return (
    <Dialog open={open} onOpenChange={(v) => { if (!v) onClose(); }}>
      <DialogContent className="sm:max-w-lg">
        <DialogHeader>
          <DialogTitle>{editEntry ? 'Editar lançamento' : 'Novo lançamento'}</DialogTitle>
        </DialogHeader>
        <div className="space-y-4">
          <div>
            <Label htmlFor="entry-type">Tipo</Label>
            <Select
              value={form.type}
              onValueChange={(v) => setForm((f) => ({ ...f, type: v as FinancialEntryType }))}
            >
              <SelectTrigger id="entry-type" className="mt-1"><SelectValue /></SelectTrigger>
              <SelectContent>
                <SelectItem value="Receivable">A receber</SelectItem>
                <SelectItem value="Payable">A pagar</SelectItem>
              </SelectContent>
            </Select>
          </div>

          <div>
            <Label htmlFor="entry-description">Descrição *</Label>
            <Input id="entry-description" placeholder="Ex: Serviço de manutenção" value={form.description} onChange={set('description')} className="mt-1" />
          </div>

          {form.type === 'Receivable' ? (
            <div>
              <Label htmlFor="entry-client">Cliente (opcional)</Label>
              <ClientCombobox
                inputId="entry-client"
                selected={form.clientId ? { id: form.clientId, name: form.clientName } : null}
                onSelect={(client) => setForm((f) => ({ ...f, clientId: client?.id ?? '', clientName: client?.name ?? '' }))}
              />
            </div>
          ) : (
            <div>
              <Label htmlFor="entry-supplier">Fornecedor</Label>
              <Input id="entry-supplier" autoComplete="organization" placeholder="Nome do fornecedor..." value={form.supplierName} onChange={set('supplierName')} className="mt-1" />
            </div>
          )}

          <div className="grid grid-cols-2 gap-3">
            <div>
              <Label htmlFor="entry-amount">Valor (R$) *</Label>
              <MoneyInput id="entry-amount" value={form.amount} onChange={set('amount')} className="mt-1" />
            </div>
            <div>
              <Label htmlFor="entry-due-date">Vencimento *</Label>
              <Input id="entry-due-date" type="date" value={form.dueDate} onChange={set('dueDate')} min={DUE_DATE_MIN} max={dueDateMax()} className="mt-1" />
            </div>
          </div>

          <div>
            <Label htmlFor="entry-category">Categoria *</Label>
            <Select value={form.category} onValueChange={(v) => setForm((f) => ({ ...f, category: v }))}>
              <SelectTrigger id="entry-category" className="mt-1"><SelectValue placeholder="Selecione..." /></SelectTrigger>
              <SelectContent>
                {CATEGORIES.map((c) => <SelectItem key={c} value={c}>{c}</SelectItem>)}
              </SelectContent>
            </Select>
          </div>

          <div>
            <Label htmlFor="entry-notes">Observações</Label>
            <Textarea id="entry-notes" placeholder="Opcional..." value={form.notes} onChange={set('notes')} className="mt-1" rows={3} />
          </div>

          <Button className="w-full" onClick={handleSubmit} disabled={isPending}>
            {isPending ? 'Salvando...' : editEntry ? 'Salvar alterações' : 'Criar lançamento'}
          </Button>
        </div>
      </DialogContent>
    </Dialog>
  );
}
