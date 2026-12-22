import { useEffect, useState } from 'react';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { toast } from 'sonner';
import MoneyInput from '@/components/MoneyInput';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Dialog, DialogContent, DialogDescription, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import api from '@/lib/axios';
import { getApiErrorMessage } from '@/lib/api-error';
import { parseMoneyPtBR } from '@/lib/utils';
import { useSingleSubmit } from '@/hooks/useSingleSubmit';
import type { CashMovementType } from '@/types';

const MOVEMENT_TEXT: Record<CashMovementType, { title: string; notesLabel: string; placeholder: string; done: string }> = {
  Withdrawal: { title: 'Sangria', notesLabel: 'Motivo', placeholder: 'Ex.: pagamento de fornecedor', done: 'Sangria registrada.' },
  Deposit: { title: 'Suprimento', notesLabel: 'Observação', placeholder: 'Ex.: troco para o caixa', done: 'Suprimento registrado.' },
};

export default function CashMovementDialog({ type, sessionId, onClose }: { type: CashMovementType | null; sessionId: string; onClose: () => void }) {
  const qc = useQueryClient();
  const [amount, setAmount] = useState('');
  const [notes, setNotes] = useState('');

  useEffect(() => { if (type) { setAmount(''); setNotes(''); } }, [type]);

  const movementMutation = useMutation({
    mutationFn: (movementType: CashMovementType) =>
      api.post(`/api/cash-register/${sessionId}/movement`, {
        type: movementType,
        amount: parseMoneyPtBR(amount),
        notes: notes.trim() || null,
      }),
    onSuccess: (_, movementType) => {
      qc.invalidateQueries({ queryKey: ['cash-register-report', sessionId] });
      toast.success(MOVEMENT_TEXT[movementType].done);
      onClose();
    },
    onError: (e) => toast.error(getApiErrorMessage(e, 'Erro ao registrar a movimentação.')),
  });
  const submitOnce = useSingleSubmit(movementMutation.isPending);

  if (!type) return null;
  const text = MOVEMENT_TEXT[type];

  const handleSubmit = () => {
    if (parseMoneyPtBR(amount) <= 0) { toast.error('Informe um valor maior que zero.'); return; }
    submitOnce(() => movementMutation.mutateAsync(type));
  };

  return (
    <Dialog open onOpenChange={(isOpen) => { if (!isOpen) onClose(); }}>
      <DialogContent className="max-w-sm">
        <DialogHeader>
          <DialogTitle>{text.title}</DialogTitle>
          <DialogDescription>
            {type === 'Withdrawal' ? 'Dinheiro que sai da gaveta.' : 'Dinheiro que entra na gaveta.'}
          </DialogDescription>
        </DialogHeader>
        <form className="space-y-4" onSubmit={(e) => { e.preventDefault(); handleSubmit(); }}>
          <div>
            <Label htmlFor="movement-amount">Valor</Label>
            <MoneyInput id="movement-amount" value={amount} onChange={(e) => setAmount(e.target.value)} className="mt-1" autoFocus />
          </div>
          <div>
            <Label htmlFor="movement-notes">{text.notesLabel}</Label>
            <Input id="movement-notes" value={notes} onChange={(e) => setNotes(e.target.value)} placeholder={text.placeholder} className="mt-1" />
          </div>
          <div className="flex justify-end gap-2">
            <Button type="button" variant="outline" onClick={onClose}>Voltar</Button>
            <Button type="submit" disabled={movementMutation.isPending}>
              {movementMutation.isPending ? 'Registrando...' : `Registrar ${text.title.toLowerCase()}`}
            </Button>
          </div>
        </form>
      </DialogContent>
    </Dialog>
  );
}
