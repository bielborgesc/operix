import { useEffect, useState } from 'react';
import { Check, Pencil, Plus, Trash2, X } from 'lucide-react';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { toast } from 'sonner';
import ConfirmDialog from '@/components/ConfirmDialog';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Dialog, DialogContent, DialogDescription, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import api from '@/lib/axios';
import { getApiErrorMessage } from '@/lib/api-error';
import { useSingleSubmit } from '@/hooks/useSingleSubmit';
import type { ProductCategory } from '@/types';

interface CategoriesDialogProps {
  open: boolean;
  onClose: () => void;
  categories: ProductCategory[];
  canDelete: boolean;
}

/** Creates, renames and deletes product categories. Errors stay on screen, next to the list. */
export default function CategoriesDialog({ open, onClose, categories, canDelete }: CategoriesDialogProps) {
  const qc = useQueryClient();
  const [newName, setNewName] = useState('');
  const [editing, setEditing] = useState<{ id: string; name: string } | null>(null);
  const [deleteTarget, setDeleteTarget] = useState<ProductCategory | null>(null);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (open) { setNewName(''); setEditing(null); setError(null); }
  }, [open]);

  const refresh = () => {
    qc.invalidateQueries({ queryKey: ['product-categories'] });
    // Product cards show the category name.
    qc.invalidateQueries({ queryKey: ['products'] });
  };

  const createMutation = useMutation({
    mutationFn: (name: string) => api.post('/api/product-categories', { name }),
    onSuccess: () => { setNewName(''); setError(null); refresh(); toast.success('Categoria criada.'); },
    onError: (e) => setError(getApiErrorMessage(e, 'Erro ao criar a categoria.')),
  });
  const renameMutation = useMutation({
    mutationFn: ({ id, name }: { id: string; name: string }) => api.put(`/api/product-categories/${id}`, { name }),
    onSuccess: () => { setEditing(null); setError(null); refresh(); toast.success('Categoria renomeada.'); },
    onError: (e) => setError(getApiErrorMessage(e, 'Erro ao renomear a categoria.')),
  });
  const deleteMutation = useMutation({
    mutationFn: (category: ProductCategory) => api.delete(`/api/product-categories/${category.id}`),
    onSuccess: () => { setError(null); refresh(); toast.success('Categoria excluída.'); },
    // E.g. 422 "Não é possível excluir: 3 produtos usam esta categoria."
    onError: (e) => setError(getApiErrorMessage(e, 'Erro ao excluir a categoria.')),
  });
  const submitCreate = useSingleSubmit(createMutation.isPending);
  const submitRename = useSingleSubmit(renameMutation.isPending);

  const handleCreate = () => {
    const name = newName.trim();
    if (!name) return;
    submitCreate(() => createMutation.mutateAsync(name));
  };

  const handleRename = () => {
    if (!editing) return;
    const name = editing.name.trim();
    const current = categories.find((c) => c.id === editing.id);
    if (!name || name === current?.name) { setEditing(null); return; }
    submitRename(() => renameMutation.mutateAsync({ id: editing.id, name }));
  };

  return (
    <>
      <Dialog open={open} onOpenChange={(isOpen) => { if (!isOpen) onClose(); }}>
        <DialogContent className="max-w-md max-h-[90vh] overflow-y-auto">
          <DialogHeader>
            <DialogTitle>Categorias</DialogTitle>
            <DialogDescription>Agrupam os produtos no Estoque e no PDV.</DialogDescription>
          </DialogHeader>

          <form className="flex gap-2" onSubmit={(e) => { e.preventDefault(); handleCreate(); }}>
            <Input
              aria-label="Nome da nova categoria"
              value={newName}
              onChange={(e) => setNewName(e.target.value)}
              placeholder="Nova categoria"
              maxLength={100}
              autoComplete="off"
            />
            <Button type="submit" disabled={!newName.trim() || createMutation.isPending} className="shrink-0">
              <Plus size={14} className="mr-1" /> Criar
            </Button>
          </form>

          {error && <p role="alert" className="text-sm text-destructive break-words">{error}</p>}

          {categories.length === 0 ? (
            <p className="text-sm text-muted-foreground text-center py-6">Nenhuma categoria ainda.</p>
          ) : (
            <ul className="divide-y rounded-lg border">
              {categories.map((category) => (
                <li key={category.id} className="flex items-center gap-2 px-3 py-2 min-h-[48px]">
                  {editing?.id === category.id ? (
                    <form className="flex flex-1 items-center gap-1" onSubmit={(e) => { e.preventDefault(); handleRename(); }}>
                      <Input
                        aria-label={`Novo nome de ${category.name}`}
                        value={editing.name}
                        onChange={(e) => setEditing({ id: category.id, name: e.target.value })}
                        onKeyDown={(e) => { if (e.key === 'Escape') { e.stopPropagation(); setEditing(null); } }}
                        maxLength={100}
                        autoFocus
                        className="h-8"
                      />
                      <Button type="submit" variant="ghost" size="icon" className="h-10 w-10 shrink-0" aria-label="Salvar nome" disabled={renameMutation.isPending}>
                        <Check size={14} />
                      </Button>
                      <Button type="button" variant="ghost" size="icon" className="h-10 w-10 shrink-0" aria-label="Desistir de renomear" onClick={() => setEditing(null)}>
                        <X size={14} />
                      </Button>
                    </form>
                  ) : (
                    <>
                      <span className="flex-1 min-w-0 text-sm truncate" title={category.name}>{category.name}</span>
                      <Button
                        variant="ghost" size="icon" className="h-10 w-10 shrink-0"
                        aria-label={`Renomear ${category.name}`}
                        onClick={() => { setError(null); setEditing({ id: category.id, name: category.name }); }}
                      >
                        <Pencil size={14} />
                      </Button>
                      {canDelete && (
                        <Button
                          variant="ghost" size="icon" className="h-10 w-10 shrink-0 text-destructive"
                          aria-label={`Excluir ${category.name}`}
                          onClick={() => { setError(null); setDeleteTarget(category); }}
                        >
                          <Trash2 size={14} />
                        </Button>
                      )}
                    </>
                  )}
                </li>
              ))}
            </ul>
          )}
        </DialogContent>
      </Dialog>

      <ConfirmDialog
        open={!!deleteTarget}
        onClose={() => setDeleteTarget(null)}
        onConfirm={() => { if (deleteTarget) deleteMutation.mutate(deleteTarget); setDeleteTarget(null); }}
        title={`Excluir a categoria ${deleteTarget?.name ?? ''}?`}
        description="Só dá para excluir uma categoria que nenhum produto usa. Não dá para desfazer."
        confirmLabel="Excluir"
      />
    </>
  );
}
