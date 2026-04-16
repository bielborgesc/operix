import { useState } from 'react';
import { Plus, Pencil, Trash2, Check } from 'lucide-react';
import PageHeader from '@/components/PageHeader';
import StatusBadge from '@/components/StatusBadge';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Textarea } from '@/components/ui/textarea';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { Dialog, DialogContent, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import { financialEntries, formatCurrency, type FinancialEntry } from '@/lib/dummy-data';
import { useApp } from '@/lib/app-context';
import { cn } from '@/lib/utils';
import { toast } from 'sonner';
import ConfirmDialog from '@/components/ConfirmDialog';

export default function FinanceiroPage() {
  const { currentCompany } = useApp();
  const [tab, setTab] = useState<'receber' | 'pagar'>('receber');
  const [newOpen, setNewOpen] = useState(false);
  const [deleteId, setDeleteId] = useState<string | null>(null);

  const entries = financialEntries.filter(e => e.companyId === currentCompany.id && e.type === tab);

  const totalAberto = entries.filter(e => e.status === 'em_aberto').reduce((s, e) => s + e.value, 0);
  const totalRecebido = entries.filter(e => e.status === 'recebido' || e.status === 'pago').reduce((s, e) => s + e.value, 0);
  const totalVencido = entries.filter(e => e.status === 'vencido').reduce((s, e) => s + e.value, 0);

  const summaryCards = [
    { label: 'Total em aberto', value: totalAberto, cls: 'border-l-accent' },
    { label: tab === 'receber' ? 'Total recebido no mês' : 'Total pago no mês', value: totalRecebido, cls: 'border-l-success' },
    { label: 'Vencidos', value: totalVencido, cls: 'border-l-destructive' },
  ];

  return (
    <div>
      <PageHeader
        title="Financeiro"
        subtitle="Acompanhe entradas e saídas do seu negócio"
        action={<Button onClick={() => setNewOpen(true)} className="bg-accent text-accent-foreground hover:bg-accent/90"><Plus size={16} className="mr-1" /> Novo lançamento</Button>}
      />

      {/* Tabs */}
      <div className="flex gap-2 mb-4">
        {(['receber', 'pagar'] as const).map(t => (
          <button key={t} onClick={() => setTab(t)} className={cn(
            "px-4 py-2 rounded-md text-sm font-medium transition-colors",
            tab === t ? "bg-primary text-primary-foreground" : "bg-muted text-muted-foreground hover:bg-muted/80"
          )}>
            {t === 'receber' ? 'Contas a Receber' : 'Contas a Pagar'}
          </button>
        ))}
      </div>

      {/* Summary */}
      <div className="grid grid-cols-1 sm:grid-cols-3 gap-4 mb-6">
        {summaryCards.map(c => (
          <div key={c.label} className={cn("bg-card rounded-lg p-4 border-l-4 shadow-sm", c.cls)}>
            <p className="text-sm text-muted-foreground">{c.label}</p>
            <p className="text-xl font-bold mt-1 currency">{formatCurrency(c.value)}</p>
          </div>
        ))}
      </div>

      {/* Table */}
      <div className="bg-card rounded-lg shadow-sm overflow-x-auto">
        <table className="w-full text-sm min-w-[600px]">
          <thead>
            <tr className="border-b text-left text-muted-foreground">
              <th className="p-4 font-medium">Descrição</th>
              <th className="p-4 font-medium">{tab === 'receber' ? 'Cliente' : 'Fornecedor'}</th>
              <th className="p-4 font-medium">Vencimento</th>
              <th className="p-4 font-medium">Valor</th>
              <th className="p-4 font-medium">Status</th>
              <th className="p-4 font-medium">Ações</th>
            </tr>
          </thead>
          <tbody>
            {entries.map((e, i) => (
              <tr key={e.id} className={cn("border-b last:border-0", i % 2 === 1 && "bg-muted/20")}>
                <td className="p-4">{e.description}</td>
                <td className="p-4">{e.clientOrSupplier}</td>
                <td className="p-4 text-muted-foreground">{e.dueDate}</td>
                <td className="p-4 font-medium currency">{formatCurrency(e.value)}</td>
                <td className="p-4"><StatusBadge status={e.status} /></td>
                <td className="p-4">
                  <div className="flex gap-1">
                    {e.status === 'em_aberto' && (
                      <button className="p-1.5 rounded hover:bg-muted text-success" title="Receber" onClick={() => toast.success('Marcado como recebido!')}><Check size={15} /></button>
                    )}
                    <button className="p-1.5 rounded hover:bg-muted"><Pencil size={15} /></button>
                    <button className="p-1.5 rounded hover:bg-muted text-destructive" onClick={() => setDeleteId(e.id)}><Trash2 size={15} /></button>
                  </div>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      {/* New entry modal */}
      <Dialog open={newOpen} onOpenChange={setNewOpen}>
        <DialogContent className="sm:max-w-lg">
          <DialogHeader><DialogTitle>Novo lançamento</DialogTitle></DialogHeader>
          <div className="space-y-4">
            <div>
              <Label>Tipo</Label>
              <Select><SelectTrigger className="mt-1"><SelectValue placeholder="Selecione..." /></SelectTrigger>
                <SelectContent>
                  <SelectItem value="receber">A receber</SelectItem>
                  <SelectItem value="pagar">A pagar</SelectItem>
                </SelectContent>
              </Select>
            </div>
            <div><Label>Descrição</Label><Input placeholder="Ex: Serviço de manutenção" className="mt-1" /></div>
            <div><Label>Cliente ou Fornecedor</Label><Input placeholder="Nome..." className="mt-1" /></div>
            <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
              <div><Label>Valor (R$)</Label><Input placeholder="0,00" className="mt-1" /></div>
              <div><Label>Vencimento</Label><Input type="date" className="mt-1" /></div>
            </div>
            <div>
              <Label>Categoria</Label>
              <Select><SelectTrigger className="mt-1"><SelectValue placeholder="Selecione..." /></SelectTrigger>
                <SelectContent>
                  <SelectItem value="servicos">Serviços</SelectItem>
                  <SelectItem value="aluguel">Aluguel</SelectItem>
                  <SelectItem value="fornecedores">Fornecedores</SelectItem>
                  <SelectItem value="utilidades">Utilidades</SelectItem>
                  <SelectItem value="outros">Outros</SelectItem>
                </SelectContent>
              </Select>
            </div>
            <div><Label>Observações</Label><Textarea placeholder="Opcional..." className="mt-1" /></div>
            <Button className="w-full" onClick={() => { setNewOpen(false); toast.success('Lançamento criado com sucesso!'); }}>Salvar</Button>
          </div>
        </DialogContent>
      </Dialog>

      <ConfirmDialog open={!!deleteId} onClose={() => setDeleteId(null)} onConfirm={() => { setDeleteId(null); toast.success('Lançamento excluído!'); }} title="Excluir lançamento?" description="Tem certeza? Esta ação não pode ser desfeita." />
    </div>
  );
}
