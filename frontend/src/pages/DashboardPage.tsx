import { ClipboardList, CheckCircle, ArrowUpRight, ArrowDownRight } from 'lucide-react';
import { Link } from 'react-router-dom';
import { BarChart, Bar, XAxis, YAxis, Tooltip, ResponsiveContainer, CartesianGrid } from 'recharts';
import PageHeader from '@/components/PageHeader';
import StatusBadge from '@/components/StatusBadge';
import { serviceOrders, cashFlowData, formatCurrency } from '@/lib/dummy-data';
import { useApp } from '@/lib/app-context';
import { cn } from '@/lib/utils';

const totalEntradas = cashFlowData.reduce((s, d) => s + d.entradas, 0);
const totalSaidas = cashFlowData.reduce((s, d) => s + d.saidas, 0);

export default function DashboardPage() {
  const { currentUser, currentCompany } = useApp();
  const firstName = currentUser.name.split(' ')[0];

  const companyOrders = serviceOrders.filter(o => o.companyId === currentCompany.id);

  const kpis = [
    { label: 'OS Abertas', value: String(companyOrders.filter(o => o.status === 'aberta').length), icon: ClipboardList, border: 'border-l-primary' },
    { label: 'OS Concluídas hoje', value: '0', icon: CheckCircle, border: 'border-l-success' },
    { label: 'A Receber (mês)', value: formatCurrency(3075), icon: ArrowUpRight, border: 'border-l-accent' },
    { label: 'A Pagar (mês)', value: formatCurrency(4499.9), icon: ArrowDownRight, border: 'border-l-destructive' },
  ];

  return (
    <div>
      <PageHeader title={`Bom dia, ${firstName} 👋`} subtitle="Sexta-feira, 27 de março de 2026" />

      {/* KPIs */}
      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4 mb-6">
        {kpis.map(k => (
          <div key={k.label} className={cn("bg-card rounded-lg p-5 border-l-4 shadow-sm", k.border)}>
            <div className="flex items-center justify-between">
              <p className="text-sm text-muted-foreground">{k.label}</p>
              <k.icon size={20} className="text-muted-foreground" />
            </div>
            <p className="text-2xl font-bold mt-2 currency">{k.value}</p>
          </div>
        ))}
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-5 gap-6">
        {/* Recent OS */}
        <div className="lg:col-span-3 bg-card rounded-lg shadow-sm p-5">
          <div className="flex items-center justify-between mb-4">
            <h2 className="font-semibold text-foreground">Últimas Ordens de Serviço</h2>
            <Link to="/ordens" className="text-sm text-primary hover:underline">Ver todas</Link>
          </div>
          <div className="overflow-x-auto">
            <table className="w-full text-sm">
              <thead>
                <tr className="border-b text-left text-muted-foreground">
                  <th className="pb-2 font-medium">#OS</th>
                  <th className="pb-2 font-medium">Cliente</th>
                  <th className="pb-2 font-medium hidden sm:table-cell">Serviço</th>
                  <th className="pb-2 font-medium">Status</th>
                  <th className="pb-2 font-medium hidden md:table-cell">Data</th>
                </tr>
              </thead>
              <tbody>
                {companyOrders.slice(0, 5).map((os, i) => (
                  <tr key={os.id} className={cn("border-b last:border-0", i % 2 === 1 && "bg-muted/30")}>
                    <td className="py-3 font-medium">{os.number}</td>
                    <td className="py-3">{os.clientName}</td>
                    <td className="py-3 hidden sm:table-cell">{os.service}</td>
                    <td className="py-3"><StatusBadge status={os.status} /></td>
                    <td className="py-3 text-muted-foreground hidden md:table-cell">{os.openDate}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>

        {/* Cash flow chart */}
        <div className="lg:col-span-2 bg-card rounded-lg shadow-sm p-5">
          <h2 className="font-semibold text-foreground mb-4">Fluxo do mês</h2>
          <div className="h-48">
            <ResponsiveContainer width="100%" height="100%">
              <BarChart data={cashFlowData} barGap={2}>
                <CartesianGrid strokeDasharray="3 3" vertical={false} stroke="hsl(var(--border))" />
                <XAxis dataKey="day" tick={{ fontSize: 11 }} stroke="hsl(var(--muted-foreground))" />
                <YAxis tick={{ fontSize: 11 }} stroke="hsl(var(--muted-foreground))" />
                <Tooltip formatter={(v: number) => formatCurrency(v)} contentStyle={{ borderRadius: 8, border: '1px solid hsl(var(--border))' }} />
                <Bar dataKey="entradas" fill="hsl(var(--primary))" radius={[3, 3, 0, 0]} />
                <Bar dataKey="saidas" fill="hsl(var(--accent))" radius={[3, 3, 0, 0]} />
              </BarChart>
            </ResponsiveContainer>
          </div>
          <div className="flex flex-col sm:flex-row justify-between text-sm mt-4 pt-4 border-t gap-1">
            <span className="text-muted-foreground">Entradas: <strong className="text-foreground">{formatCurrency(totalEntradas)}</strong></span>
            <span className="text-muted-foreground">Saídas: <strong className="text-foreground">{formatCurrency(totalSaidas)}</strong></span>
          </div>
          <p className="text-sm font-semibold mt-2">Saldo: {formatCurrency(totalEntradas - totalSaidas)}</p>
        </div>
      </div>
    </div>
  );
}
