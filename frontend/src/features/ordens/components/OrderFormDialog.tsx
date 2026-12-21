import { useEffect, useState } from 'react';
import { Plus, X } from 'lucide-react';
import { toast } from 'sonner';
import { usePermissions } from '@/hooks/use-permissions';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Textarea } from '@/components/ui/textarea';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { Dialog, DialogContent, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import IconButton from '@/components/IconButton';
import MoneyInput from '@/components/MoneyInput';
import ClientCombobox, { type SelectedClient } from '@/components/ClientCombobox';
import { formatPtBR, parseMoneyPtBR } from '@/lib/utils';
import type { Member, ServiceOrder } from '@/types';

interface ServiceItemForm { name: string; price: string; }
interface ServicePartForm { description: string; value: string; }

interface OSForm {
  clientId: string;
  clientName: string;
  assignedToId: string;
  description: string;
  internalNotes: string;
  expectedDate: string;
  services: ServiceItemForm[];
  parts: ServicePartForm[];
}

const emptyForm = (): OSForm => ({
  clientId: '', clientName: '', assignedToId: '', description: '',
  internalNotes: '', expectedDate: '', services: [], parts: [],
});


interface OrderFormDialogProps {
  open: boolean;
  onClose: () => void;
  editOS: ServiceOrder | null;
  members: Member[];
  onSubmit: (body: object) => void;
  isPending: boolean;
}

export default function OrderFormDialog({ open, onClose, editOS, members, onSubmit, isPending }: OrderFormDialogProps) {
  const { canEditClients, role } = usePermissions();
  const isTechnician = role === 'Technician';
  // Only active members with an account can own an order; pending invites have no user yet.
  const assignableMembers = members.filter((m): m is Member & { userId: string } => m.status === 'Active' && m.userId !== null);
  const [form, setForm] = useState<OSForm>(emptyForm());
  const [services, setServices] = useState<ServiceItemForm[]>([]);
  const [parts, setParts] = useState<ServicePartForm[]>([]);

  useEffect(() => {
    if (!open) return;
    if (editOS) {
      setForm({
        clientId: editOS.clientId,
        clientName: editOS.clientName,
        assignedToId: editOS.assignedToId ?? '',
        description: editOS.description,
        internalNotes: editOS.internalNotes ?? '',
        expectedDate: editOS.expectedDate ? editOS.expectedDate.slice(0, 10) : '',
        services: [],
        parts: [],
      });
      setServices(editOS.services.map((s) => ({ name: s.name, price: formatPtBR(s.price) })));
      setParts(editOS.parts.map((p) => ({ description: p.description, value: formatPtBR(p.value) })));
    } else {
      setForm(emptyForm());
      setServices([]);
      setParts([]);
    }
  }, [open, editOS]);

  const selectedClient: SelectedClient | null = form.clientId ? { id: form.clientId, name: form.clientName } : null;
  const selectClient = (client: SelectedClient | null) =>
    setForm((f) => ({ ...f, clientId: client?.id ?? '', clientName: client?.name ?? '' }));

  const addService = () => setServices((s) => [...s, { name: '', price: '' }]);
  const removeService = (i: number) => setServices((s) => s.filter((_, idx) => idx !== i));
  const setService = (i: number, field: keyof ServiceItemForm, val: string) =>
    setServices((s) => s.map((item, idx) => idx === i ? { ...item, [field]: val } : item));

  const addPart = () => setParts((p) => [...p, { description: '', value: '' }]);
  const removePart = (i: number) => setParts((p) => p.filter((_, idx) => idx !== i));
  const setPart = (i: number, field: keyof ServicePartForm, val: string) =>
    setParts((p) => p.map((item, idx) => idx === i ? { ...item, [field]: val } : item));

  const handleSubmit = () => {
    if (!form.clientId) { toast.error('Selecione um cliente'); return; }
    if (!form.description.trim()) { toast.error('Informe a descrição do problema'); return; }

    const body = {
      clientId: form.clientId,
      assignedToId: form.assignedToId || null,
      description: form.description,
      internalNotes: form.internalNotes || null,
      expectedDate: form.expectedDate || null,
      services: services.filter((s) => s.name).map((s) => ({ name: s.name, price: parseMoneyPtBR(s.price) })),
      parts: parts.filter((p) => p.description).map((p) => ({ description: p.description, value: parseMoneyPtBR(p.value) })),
    };
    onSubmit(body);
  };

  return (
    <Dialog open={open} onOpenChange={(v) => { if (!v) onClose(); }}>
      <DialogContent className="sm:max-w-xl max-h-[90vh] overflow-y-auto">
        <DialogHeader>
          <DialogTitle>{editOS ? 'Editar OS' : 'Nova Ordem de Serviço'}</DialogTitle>
        </DialogHeader>
        <div className="space-y-4">
          {/* Client */}
          {!editOS && (
            <div>
              <Label htmlFor="os-client">Cliente *</Label>
              <ClientCombobox inputId="os-client" selected={selectedClient} onSelect={selectClient} allowQuickCreate={canEditClients}
                emptyHint={isTechnician ? 'Você vê só os clientes das suas OS. Para um cliente novo, peça a um gerente para abrir a primeira OS.' : undefined} />
            </div>
          )}

          <div>
            <Label htmlFor="os-description">Descrição do problema *</Label>
            <Textarea
              id="os-description"
              placeholder="Descreva o problema relatado pelo cliente..."
              value={form.description}
              onChange={(e) => setForm((f) => ({ ...f, description: e.target.value }))}
              className="mt-1" rows={3}
            />
          </div>

          <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
            {/* Technicians are always the assignee of their own orders (backend rule). */}
            {!isTechnician && <div>
              <Label htmlFor="os-assignee">Responsável</Label>
              <Select
                value={form.assignedToId || 'none'}
                onValueChange={(v) => setForm((f) => ({ ...f, assignedToId: v === 'none' ? '' : v }))}
              >
                <SelectTrigger id="os-assignee" className="mt-1"><SelectValue placeholder="Nenhum" /></SelectTrigger>
                <SelectContent>
                  <SelectItem value="none">Nenhum</SelectItem>
                  {assignableMembers.map((m) => (
                    <SelectItem key={m.userId} value={m.userId}>{m.userName}</SelectItem>
                  ))}
                </SelectContent>
              </Select>
            </div>}
            <div>
              <Label htmlFor="os-expected-date">Data prevista</Label>
              <Input
                id="os-expected-date"
                type="date"
                value={form.expectedDate}
                onChange={(e) => setForm((f) => ({ ...f, expectedDate: e.target.value }))}
                className="mt-1"
              />
            </div>
          </div>

          <div>
            <Label htmlFor="os-notes">Notas internas</Label>
            <Textarea
              id="os-notes"
              placeholder="Visível apenas pela equipe..."
              value={form.internalNotes}
              onChange={(e) => setForm((f) => ({ ...f, internalNotes: e.target.value }))}
              className="mt-1" rows={2}
            />
          </div>

          {/* Services */}
          <div className="border-t pt-4">
            <div className="flex items-center justify-between mb-3">
              <h3 className="text-sm font-medium">Serviços</h3>
              <Button type="button" variant="outline" size="sm" onClick={addService} aria-label="Adicionar serviço"><Plus size={14} className="mr-1" aria-hidden />Adicionar</Button>
            </div>
            {services.map((s, i) => (
              <div key={i} className="flex gap-2 mb-2">
                <Input aria-label="Nome do serviço" placeholder="Nome do serviço" value={s.name} onChange={(e) => setService(i, 'name', e.target.value)} className="flex-1" />
                <MoneyInput aria-label="Preço do serviço" value={s.price} onChange={(e) => setService(i, 'price', e.target.value)} className="w-28" />
                <IconButton icon={X} label="Remover serviço" tone="destructive" onClick={() => removeService(i)} />
              </div>
            ))}
          </div>

          {/* Parts */}
          <div className="border-t pt-4">
            <div className="flex items-center justify-between mb-3">
              <h3 className="text-sm font-medium">Peças / Materiais</h3>
              <Button type="button" variant="outline" size="sm" onClick={addPart} aria-label="Adicionar peça"><Plus size={14} className="mr-1" aria-hidden />Adicionar</Button>
            </div>
            {parts.map((p, i) => (
              <div key={i} className="flex gap-2 mb-2">
                <Input aria-label="Descrição da peça" placeholder="Descrição" value={p.description} onChange={(e) => setPart(i, 'description', e.target.value)} className="flex-1" />
                <MoneyInput aria-label="Valor da peça" value={p.value} onChange={(e) => setPart(i, 'value', e.target.value)} className="w-28" />
                <IconButton icon={X} label="Remover peça" tone="destructive" onClick={() => removePart(i)} />
              </div>
            ))}
          </div>

          <Button className="w-full" onClick={handleSubmit} disabled={isPending}>
            {isPending ? 'Salvando...' : editOS ? 'Salvar alterações' : 'Criar OS'}
          </Button>
        </div>
      </DialogContent>
    </Dialog>
  );
}
