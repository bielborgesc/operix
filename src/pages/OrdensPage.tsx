import { useState } from 'react';
import { Search, Eye, Pencil, Trash2, X, Plus } from 'lucide-react';
import { motion, AnimatePresence } from 'framer-motion';
import PageHeader from '@/components/PageHeader';
import StatusBadge from '@/components/StatusBadge';
import ConfirmDialog from '@/components/ConfirmDialog';
import EmptyState from '@/components/EmptyState';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Textarea } from '@/components/ui/textarea';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { Dialog, DialogContent, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import { serviceOrders, formatCurrency, getStatusLabel, type ServiceOrder } from '@/lib/dummy-data';
import { useApp } from '@/lib/app-context';
import { cn } from '@/lib/utils';
import { toast } from 'sonner';

export default function OrdensPage() {
  const { currentCompany, companyMembers } = useApp();
  const [search, setSearch] = useState('');
  const [statusFilter, setStatusFilter] = useState('all');
  const [selectedOS, setSelectedOS] = useState<ServiceOrder | null>(null);
  const [drawerOpen, setDrawerOpen] = useState(false);
  const [newOSOpen, setNewOSOpen] = useState(false);
  const [deleteConfirm, setDeleteConfirm] = useState<string | null>(null);

  const companyOrders = serviceOrders.filter(os => os.companyId === currentCompany.id);
  const filtered = companyOrders.filter(os => {
    const matchSearch = os.clientName.toLowerCase().includes(search.toLowerCase()) || os.service.toLowerCase().includes(search.toLowerCase());
    const matchStatus = statusFilter === 'all' || os.status === statusFilter;
    return matchSearch && matchStatus;
  });

  const openDrawer = (os: ServiceOrder) => { setSelectedOS(os); setDrawerOpen(true); };

  return (
    <div>
      <PageHeader
        title="Ordens de Serviço"
        subtitle="Gerencie todos os chamados do seu negócio"
        action={<Button onClick={() => setNewOSOpen(true)} className="bg-accent text-accent-foreground hover:bg-accent/90"><Plus size={16} className="mr-1" /> Nova OS</Button>}
      />

      {/* Filters */}
      <div className="flex flex-col sm:flex-row gap-3 mb-4">
        <div className="relative flex-1">
          <Search size={16} className="absolute left-3 top-1/2 -translate-y-1/2 text-muted-foreground" />
          <Input placeholder="Buscar por cliente ou serviço..." value={search} onChange={e => setSearch(e.target.value)} className="pl-9" />
        </div>
        <Select value={statusFilter} onValueChange={setStatusFilter}>
          <SelectTrigger className="w-full sm:w-44"><SelectValue placeholder="Status" /></SelectTrigger>
          <SelectContent>
            <SelectItem value="all">Todos</SelectItem>
            <SelectItem value="aberta">Aberta</SelectItem>
            <SelectItem value="em_andamento">Em andamento</SelectItem>
            <SelectItem value="concluida">Concluída</SelectItem>
            <SelectItem value="cancelada">Cancelada</SelectItem>
          </SelectContent>
        </Select>
      </div>

      {/* Table */}
      {filtered.length === 0 ? (
        <EmptyState message="Nenhuma OS encontrada. Que tal criar a primeira?" actionLabel="+ Nova OS" onAction={() => setNewOSOpen(true)} />
      ) : (
        <div className="bg-card rounded-lg shadow-sm overflow-x-auto">
          <table className="w-full text-sm min-w-[600px]">
            <thead>
              <tr className="border-b text-left text-muted-foreground">
                <th className="p-4 font-medium">#OS</th>
                <th className="p-4 font-medium">Cliente</th>
                <th className="p-4 font-medium">Serviço</th>
                <th className="p-4 font-medium">Responsável</th>
                <th className="p-4 font-medium">Status</th>
                <th className="p-4 font-medium">Data</th>
                <th className="p-4 font-medium">Ações</th>
              </tr>
            </thead>
            <tbody>
              {filtered.map((os, i) => (
                <tr key={os.id} className={cn("border-b last:border-0 hover:bg-muted/30 cursor-pointer transition-colors", i % 2 === 1 && "bg-muted/20")} onClick={() => openDrawer(os)}>
                  <td className="p-4 font-medium">{os.number}</td>
                  <td className="p-4">{os.clientName}</td>
                  <td className="p-4">{os.service}</td>
                  <td className="p-4">{os.responsible}</td>
                  <td className="p-4"><StatusBadge status={os.status} /></td>
                  <td className="p-4 text-muted-foreground">{os.openDate}</td>
                  <td className="p-4">
                    <div className="flex gap-1" onClick={e => e.stopPropagation()}>
                      <button className="p-1.5 rounded hover:bg-muted" onClick={() => openDrawer(os)}><Eye size={15} /></button>
                      <button className="p-1.5 rounded hover:bg-muted"><Pencil size={15} /></button>
                      <button className="p-1.5 rounded hover:bg-muted text-destructive" onClick={() => setDeleteConfirm(os.id)}><Trash2 size={15} /></button>
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {/* Drawer */}
      <AnimatePresence>
        {drawerOpen && selectedOS && (
          <>
            <motion.div initial={{ opacity: 0 }} animate={{ opacity: 0.3 }} exit={{ opacity: 0 }} className="fixed inset-0 bg-foreground z-50" onClick={() => setDrawerOpen(false)} />
            <motion.div initial={{ x: '100%' }} animate={{ x: 0 }} exit={{ x: '100%' }} transition={{ type: 'spring', damping: 30, stiffness: 300 }} className="fixed right-0 top-0 h-full w-full max-w-md bg-card shadow-xl z-50 flex flex-col">
              <div className="p-6 border-b flex items-center justify-between">
                <div>
                  <h3 className="text-lg font-bold">#{selectedOS.number} — {selectedOS.clientName}</h3>
                  <StatusBadge status={selectedOS.status} />
                </div>
                <button onClick={() => setDrawerOpen(false)} className="p-2 hover:bg-muted rounded"><X size={20} /></button>
              </div>
              <div className="flex-1 overflow-y-auto p-6 space-y-6">
                <Section title="Descrição do problema"><p className="text-sm text-muted-foreground">{selectedOS.description}</p></Section>
                <Section title="Serviços executados">
                  {selectedOS.services.map((s, i) => (
                    <div key={i} className="flex justify-between text-sm py-1">
                      <span>{s.name}</span><span className="font-medium currency">{formatCurrency(s.price)}</span>
                    </div>
                  ))}
                  <div className="flex justify-between text-sm font-bold pt-2 border-t mt-2">
                    <span>Total</span><span className="currency">{formatCurrency(selectedOS.services.reduce((s, sv) => s + sv.price, 0))}</span>
                  </div>
                </Section>
                {selectedOS.notes && <Section title="Observações"><p className="text-sm text-muted-foreground">{selectedOS.notes}</p></Section>}
                <Section title="Timeline">
                  <div className="space-y-3">
                    {selectedOS.timeline.map((t, i) => (
                      <div key={i} className="flex gap-3">
                        <div className="flex flex-col items-center">
                          <div className="w-2.5 h-2.5 rounded-full bg-primary mt-1" />
                          {i < selectedOS.timeline.length - 1 && <div className="w-px flex-1 bg-border mt-1" />}
                        </div>
                        <div>
                          <p className="text-sm font-medium">{t.status}</p>
                          <p className="text-xs text-muted-foreground">{t.date} — {t.user}</p>
                        </div>
                      </div>
                    ))}
                  </div>
                </Section>
              </div>
              <div className="p-6 border-t flex gap-3">
                <Button className="flex-1">Alterar status</Button>
                <Button className="flex-1 bg-accent text-accent-foreground hover:bg-accent/90">Finalizar OS</Button>
              </div>
            </motion.div>
          </>
        )}
      </AnimatePresence>

      {/* New OS Modal */}
      <Dialog open={newOSOpen} onOpenChange={setNewOSOpen}>
        <DialogContent className="sm:max-w-lg">
          <DialogHeader><DialogTitle>Nova Ordem de Serviço</DialogTitle></DialogHeader>
          <div className="space-y-4">
            <div><Label>Cliente</Label><Input placeholder="Buscar cliente..." className="mt-1" /></div>
            <div><Label>Serviço</Label><Input placeholder="Ex: Troca de tela" className="mt-1" /></div>
            <div><Label>Descrição do problema</Label><Textarea placeholder="Descreva o problema..." className="mt-1" /></div>
            <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
              <div><Label>Data prevista</Label><Input type="date" className="mt-1" /></div>
              <div>
                <Label>Responsável</Label>
                <Select><SelectTrigger className="mt-1"><SelectValue placeholder="Selecione..." /></SelectTrigger>
                  <SelectContent>
                    {companyMembers.map(m => (
                      <SelectItem key={m.userId} value={m.userId}>{m.user.name}</SelectItem>
                    ))}
                  </SelectContent>
                </Select>
              </div>
            </div>
            <Button className="w-full" onClick={() => { setNewOSOpen(false); toast.success('OS criada com sucesso!'); }}>Salvar OS</Button>
          </div>
        </DialogContent>
      </Dialog>

      <ConfirmDialog open={!!deleteConfirm} onClose={() => setDeleteConfirm(null)} onConfirm={() => { setDeleteConfirm(null); toast.success('OS excluída com sucesso!'); }} title="Excluir OS?" description="Tem certeza? Esta ação não pode ser desfeita." />
    </div>
  );
}

function Section({ title, children }: { title: string; children: React.ReactNode }) {
  return (
    <div>
      <h4 className="text-sm font-semibold text-foreground mb-2">{title}</h4>
      {children}
    </div>
  );
}
