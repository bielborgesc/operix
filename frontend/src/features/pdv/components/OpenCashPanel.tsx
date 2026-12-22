import { useState } from 'react';
import { LockKeyhole } from 'lucide-react';
import { useMutation } from '@tanstack/react-query';
import { toast } from 'sonner';
import MoneyInput from '@/components/MoneyInput';
import { Button } from '@/components/ui/button';
import { Label } from '@/components/ui/label';
import api from '@/lib/axios';
import { getApiErrorMessage } from '@/lib/api-error';
import { parseMoneyPtBR } from '@/lib/utils';
import { useSingleSubmit } from '@/hooks/useSingleSubmit';
import type { CashRegisterSession } from '@/types';

export default function OpenCashPanel({ onOpened }: { onOpened: (session: CashRegisterSession) => void }) {
  const [amount, setAmount] = useState('');

  const openMutation = useMutation({
    mutationFn: async () => {
      const res = await api.post<{ data: CashRegisterSession }>('/api/cash-register/open', {
        openingAmount: parseMoneyPtBR(amount),
      });
      return res.data.data;
    },
    onSuccess: (session) => {
      toast.success('Caixa aberto.');
      onOpened(session);
    },
    onError: (e) => toast.error(getApiErrorMessage(e, 'Erro ao abrir o caixa.')),
  });
  const submitOnce = useSingleSubmit(openMutation.isPending);

  return (
    <div className="flex items-center justify-center py-12">
      <form
        className="bg-card rounded-lg shadow-sm border max-w-sm w-full p-6 sm:p-8 space-y-6"
        onSubmit={(e) => { e.preventDefault(); submitOnce(() => openMutation.mutateAsync()); }}
      >
        <div className="flex flex-col items-center text-center gap-3">
          <div className="w-12 h-12 rounded-full bg-primary/10 flex items-center justify-center">
            <LockKeyhole size={24} className="text-primary" aria-hidden />
          </div>
          <h1 className="text-xl font-bold">Abrir caixa</h1>
          <p className="text-muted-foreground text-sm">Informe o dinheiro que já está na gaveta para começar a vender.</p>
        </div>
        <div>
          <Label htmlFor="opening-amount">Valor inicial em dinheiro</Label>
          <MoneyInput id="opening-amount" value={amount} onChange={(e) => setAmount(e.target.value)} className="mt-1 h-11 text-lg" autoFocus />
          <p className="text-xs text-muted-foreground mt-1">Deixe em branco se a gaveta está vazia.</p>
        </div>
        <Button type="submit" disabled={openMutation.isPending} className="w-full h-11 bg-accent text-accent-foreground hover:bg-accent/90">
          {openMutation.isPending ? 'Abrindo...' : 'Abrir caixa'}
        </Button>
      </form>
    </div>
  );
}
