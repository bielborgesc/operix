import { useState } from 'react';
import { ClipboardList, CheckCircle, TrendingUp, TrendingDown, Clock } from 'lucide-react';
import { Skeleton } from '@/components/ui/skeleton';
import { Link } from 'react-router-dom';
import { useQuery } from '@tanstack/react-query';
import { useCompanyStore } from '@/stores/companyStore';
import { BarChart, Bar, XAxis, YAxis, Tooltip, ResponsiveContainer, CartesianGrid } from 'recharts';
import PageHeader from '@/components/PageHeader';
import QueryError from '@/components/QueryError';
import StatusBadge from '@/components/StatusBadge';
import MonthNav from '@/components/MonthNav';
import { useAuthStore } from '@/stores/authStore';
import { cn, formatCurrency } from '@/lib/utils';
import api from '@/lib/axios';
import { currentMonthValue, formatDayMonth, formatTimestampDate } from '@/lib/date';
import type { DashboardData } from '@/types';
import { usePermissions } from '@/hooks/usePermissions';

export default function DashboardPage() {
  const { canViewFinancial } = usePermissions();
  const { userName } = useAuthStore();
  const { companyId } = useCompanyStore();
  const firstName = (userName ?? 'Usuário').split(' ')[0];

  const [monthFilter, setMonthFilter] = useState(currentMonthValue);

  const { data, isLoading, isError, error, refetch } = useQuery({
    queryKey: ['dashboard', companyId, monthFilter],
    queryFn: async () => {
      const [year, month] = monthFilter.split('-').map(Number);
      const res = await api.get<{ data: DashboardData }>('/api/dashboard', { params: { year, month } });
      return res.data.data;
    },
    staleTime: 0,
  });

  const orderKpis = [
    {
      label: 'OS Abertas',
      value: isLoading ? '...' : String(data?.openOrders ?? 0),
      icon: ClipboardList,
      border: 'border-l-primary',
    },
    {
      label: 'OS Concluídas no mês',
      value: isLoading ? '...' : String(data?.completedThisMonthOrders ?? 0),
      sub: isLoading ? '' : `${data?.completedTodayOrders ?? 0} hoje`,
      icon: CheckCircle,
      border: 'border-l-success',
    },
  ];
  const moneyKpis = [
    {
      label: 'Recebido no mês',
      value: isLoading ? '...' : formatCurrency(data?.receivedThisMonth ?? 0),
      sub: isLoading ? '' : `${formatCurrency(data?.receivableThisMonth ?? 0)} pendente`,
      icon: TrendingUp,
      border: 'border-l-accent',
    },
    {
      label: 'Pago no mês',
      value: isLoading ? '...' : formatCurrency(data?.paidThisMonth ?? 0),
      sub: isLoading ? '' : `${formatCurrency(data?.payableThisMonth ?? 0)} pendente`,
      icon: TrendingDown,
      border: 'border-l-destructive',
    },
  ];
  // Technicians get no financial data from the API, so the money cards and the chart are hidden.
  const kpis = canViewFinancial ? [...orderKpis, ...moneyKpis] : orderKpis;

  const cashFlow = (data?.cashFlow ?? []).map((d) => ({
    day: formatDayMonth(d.date),
    entradas: d.income,
    saidas: d.expenses,
  }));

  const today = new Date().toLocaleDateString('pt-BR', { weekday: 'long', day: 'numeric', month: 'long', year: 'numeric' });
  const todayCapitalized = today.charAt(0).toUpperCase() + today.slice(1);

  return (
    <div>
      <PageHeader
        title={`Olá, ${firstName}`}
        subtitle={todayCapitalized}
        action={<MonthNav value={monthFilter} onChange={setMonthFilter} />}
      />

      {isError ? (
        <QueryError error={error} onRetry={() => refetch()} what="o painel" />
      ) : (
        <>
          <div className={cn("grid grid-cols-1 sm:grid-cols-2 gap-4 mb-6", canViewFinancial && "lg:grid-cols-4")}>
            {kpis.map((k) => (
              <div key={k.label} className={cn("bg-card rounded-lg p-5 border-l-4 shadow-sm", k.border)}>
                <div className="flex items-center justify-between">
                  <p className="text-sm text-muted-foreground">{k.label}</p>
                  <k.icon size={20} className="text-muted-foreground" aria-hidden />
                </div>
                {isLoading ? <Skeleton className="mt-2 h-8 w-24" /> : <p className="text-2xl font-bold mt-2 tabular-nums">{k.value}</p>}
                {k.sub && <p className="text-xs text-muted-foreground mt-1">{k.sub}</p>}
              </div>
            ))}
          </div>

          <div className="grid grid-cols-1 lg:grid-cols-5 gap-6">
            {/* Recent orders */}
            <div className={cn("bg-card rounded-lg shadow-sm p-5", canViewFinancial ? "lg:col-span-3" : "lg:col-span-5")}>
              <div className="flex items-center justify-between mb-4">
                <h2 className="font-semibold text-foreground">Últimas Ordens de Serviço</h2>
                <Link to="/ordens" className="-my-2 inline-flex min-h-10 items-center px-1 text-sm text-primary hover:underline">Ver todas</Link>
              </div>
              <div className="overflow-x-auto">
                <table className="w-full text-sm">
                  <thead>
                    <tr className="border-b text-left text-muted-foreground">
                      <th className="pb-2 font-medium">#OS</th>
                      <th className="pb-2 font-medium">Cliente</th>
                      <th className="pb-2 font-medium">Status</th>
                      <th className="pb-2 font-medium hidden md:table-cell">Valor</th>
                      <th className="pb-2 font-medium hidden md:table-cell">Data</th>
                    </tr>
                  </thead>
                  <tbody>
                    {isLoading && [1, 2, 3].map((row) => (
                      <tr key={row} aria-hidden className="border-b last:border-0">
                        <td colSpan={5} className="py-3"><Skeleton className="h-5 w-full" /></td>
                      </tr>
                    ))}
                    {!isLoading && (data?.recentOrders ?? []).length === 0 && (
                      <tr>
                        <td colSpan={5} className="py-8 text-center text-muted-foreground text-sm">Nenhuma ordem encontrada.</td>
                      </tr>
                    )}
                    {(data?.recentOrders ?? []).map((os, i) => (
                      <tr key={os.id} className={cn("border-b last:border-0", i % 2 === 1 && "bg-muted/30")}>
                        <td className="py-3 pr-3 font-medium tabular-nums">
                          <Link to={`/ordens?os=${os.id}`} className="inline-flex min-h-10 items-center text-primary underline-offset-4 hover:underline">{os.number}</Link>
                        </td>
                        <td className="max-w-[10rem] truncate py-3 pr-3">{os.clientName}</td>
                        <td className="py-3"><StatusBadge status={os.status} /></td>
                        <td className="py-3 hidden md:table-cell">{formatCurrency(os.totalValue)}</td>
                        <td className="py-3 text-muted-foreground hidden md:table-cell">
                          {formatTimestampDate(os.createdAt)}
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </div>

            {/* Cash flow chart */}
            {canViewFinancial && <div className="lg:col-span-2 bg-card rounded-lg shadow-sm p-5">
              <div className="flex items-center justify-between mb-1">
                <h2 className="font-semibold text-foreground">Fluxo do mês</h2>
                <span className="text-xs text-muted-foreground flex items-center gap-1">
                  <Clock size={12} /> entradas/saídas pagas
                </span>
              </div>
              <div className="h-48">
                <ResponsiveContainer width="100%" height="100%">
                  <BarChart data={cashFlow} barGap={2}>
                    <CartesianGrid strokeDasharray="3 3" vertical={false} stroke="hsl(var(--border))" />
                    <XAxis dataKey="day" tick={{ fontSize: 11 }} stroke="hsl(var(--muted-foreground))" />
                    <YAxis tick={{ fontSize: 11 }} stroke="hsl(var(--muted-foreground))" />
                    <Tooltip
                      formatter={(v: number) => formatCurrency(v)}
                      contentStyle={{ borderRadius: 8, border: '1px solid hsl(var(--border))' }}
                    />
                    <Bar dataKey="entradas" name="Entradas" fill="hsl(var(--primary))" radius={[3, 3, 0, 0]} />
                    <Bar dataKey="saidas" name="Saídas" fill="hsl(var(--accent))" radius={[3, 3, 0, 0]} />
                  </BarChart>
                </ResponsiveContainer>
              </div>
              <div className="flex flex-col sm:flex-row justify-between text-sm mt-4 pt-4 border-t gap-1">
                <span className="text-muted-foreground">
                  Entradas: <strong className="text-foreground">{formatCurrency(data?.totalIncome ?? 0)}</strong>
                </span>
                <span className="text-muted-foreground">
                  Saídas: <strong className="text-foreground">{formatCurrency(data?.totalExpenses ?? 0)}</strong>
                </span>
              </div>
              <p className="text-sm font-semibold mt-2">
                Saldo: <span className={data && data.balance >= 0 ? 'text-success' : 'text-destructive'}>
                  {formatCurrency(data?.balance ?? 0)}
                </span>
              </p>
            </div>}
          </div>
        </>
      )}
    </div>
  );
}
