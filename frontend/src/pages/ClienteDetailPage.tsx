import { useParams, Link } from 'react-router-dom';
import { ArrowLeft, Pencil } from 'lucide-react';
import { useState } from 'react';
import PageHeader from '@/components/PageHeader';
import StatusBadge from '@/components/StatusBadge';
import { clients, serviceOrders, financialEntries, formatCurrency, getInitials } from '@/lib/dummy-data';
import { useApp } from '@/lib/app-context';
import { Button } from '@/components/ui/button';
import { cn } from '@/lib/utils';

const avatarColors = ['bg-primary', 'bg-accent', 'bg-success', 'bg-destructive', 'bg-muted-foreground'];

export default function ClienteDetailPage() {
  const { id } = useParams();
  const { currentCompany } = useApp();
  const companyClients = clients.filter(c => c.companyId === currentCompany.id);
  const client = companyClients.find(c => c.id === id);
  const [tab, setTab] = useState<'os' | 'financeiro'>('os');

  if (!client) return <div className="p-8 text-muted-foreground">Cliente não encontrado.</div>;

  const clientOS = serviceOrders.filter(o => o.clientId === client.id && o.companyId === currentCompany.id);
  const clientFinance = financialEntries.filter(e => e.clientOrSupplier === client.name && e.companyId === currentCompany.id);
  const idx = companyClients.indexOf(client);

  return (
    <div>
      <Link to="/clientes" className="inline-flex items-center gap-1 text-sm text-muted-foreground hover:text-foreground mb-4">
        <ArrowLeft size={16} /> Voltar
      </Link>

      <div className="bg-card rounded-lg shadow-sm p-4 sm:p-6 mb-6 flex flex-col sm:flex-row items-start sm:items-center justify-between gap-4">
        <div className="flex items-center gap-4">
          <div className={`w-14 h-14 rounded-full ${avatarColors[idx % avatarColors.length]} flex items-center justify-center text-lg font-bold text-primary-foreground shrink-0`}>
            {getInitials(client.name)}
          </div>
          <div>
            <h2 className="text-xl font-bold text-foreground">{client.name}</h2>
            <p className="text-sm text-muted-foreground">{client.phone} · {client.email}</p>
            <p className="text-sm text-muted-foreground">{client.address}</p>
          </div>
        </div>
        <Button variant="outline"><Pencil size={14} className="mr-1" /> Editar</Button>
      </div>

      <div className="flex gap-2 mb-4">
        {(['os', 'financeiro'] as const).map(t => (
          <button key={t} onClick={() => setTab(t)} className={cn(
            "px-4 py-2 rounded-md text-sm font-medium transition-colors",
            tab === t ? "bg-primary text-primary-foreground" : "bg-muted text-muted-foreground"
          )}>
            {t === 'os' ? 'Ordens de Serviço' : 'Histórico financeiro'}
          </button>
        ))}
      </div>

      <div className="bg-card rounded-lg shadow-sm overflow-x-auto">
        {tab === 'os' ? (
          <table className="w-full text-sm min-w-[400px]">
            <thead>
              <tr className="border-b text-left text-muted-foreground">
                <th className="p-4 font-medium">#OS</th>
                <th className="p-4 font-medium">Serviço</th>
                <th className="p-4 font-medium">Status</th>
                <th className="p-4 font-medium">Data</th>
              </tr>
            </thead>
            <tbody>
              {clientOS.length === 0 ? (
                <tr><td colSpan={4} className="p-8 text-center text-muted-foreground">Nenhuma OS encontrada.</td></tr>
              ) : clientOS.map(o => (
                <tr key={o.id} className="border-b last:border-0">
                  <td className="p-4 font-medium">{o.number}</td>
                  <td className="p-4">{o.service}</td>
                  <td className="p-4"><StatusBadge status={o.status} /></td>
                  <td className="p-4 text-muted-foreground">{o.openDate}</td>
                </tr>
              ))}
            </tbody>
          </table>
        ) : (
          <table className="w-full text-sm min-w-[400px]">
            <thead>
              <tr className="border-b text-left text-muted-foreground">
                <th className="p-4 font-medium">Descrição</th>
                <th className="p-4 font-medium">Vencimento</th>
                <th className="p-4 font-medium">Valor</th>
                <th className="p-4 font-medium">Status</th>
              </tr>
            </thead>
            <tbody>
              {clientFinance.length === 0 ? (
                <tr><td colSpan={4} className="p-8 text-center text-muted-foreground">Nenhum lançamento encontrado.</td></tr>
              ) : clientFinance.map(f => (
                <tr key={f.id} className="border-b last:border-0">
                  <td className="p-4">{f.description}</td>
                  <td className="p-4 text-muted-foreground">{f.dueDate}</td>
                  <td className="p-4 font-medium currency">{formatCurrency(f.value)}</td>
                  <td className="p-4"><StatusBadge status={f.status} /></td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </div>
    </div>
  );
}
