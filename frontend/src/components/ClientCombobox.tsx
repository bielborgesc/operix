import { useEffect, useState } from 'react';
import { Check, Plus } from 'lucide-react';
import { toast } from 'sonner';
import { Input } from '@/components/ui/input';
import api from '@/lib/axios';
import { getApiErrorMessage } from '@/lib/api-error';
import type { Client, ClientView, PagedResponse } from '@/types';

export interface SelectedClient {
  id: string;
  name: string;
}

interface ClientComboboxProps {
  inputId: string;
  selected: SelectedClient | null;
  onSelect: (client: SelectedClient | null) => void;
  /** Offers "Cadastrar <name>" when the search finds nobody. */
  allowQuickCreate?: boolean;
  /** Extra line under "Nenhum cliente encontrado.", e.g. why a technician sees few clients. */
  emptyHint?: string;
}

type SearchStatus = 'idle' | 'loading' | 'done' | 'error';

const MIN_QUERY_LENGTH = 2;

/** Search field that picks an existing client by name (and optionally creates one). */
export default function ClientCombobox({ inputId, selected, onSelect, allowQuickCreate = false, emptyHint }: ClientComboboxProps) {
  const [query, setQuery] = useState(selected?.name ?? '');
  const [results, setResults] = useState<ClientView[]>([]);
  const [status, setStatus] = useState<SearchStatus>('idle');
  const [creating, setCreating] = useState(false);

  // Keep the text in sync when the parent resets or preloads the selection.
  useEffect(() => {
    setQuery(selected?.name ?? '');
  }, [selected?.id, selected?.name]);

  useEffect(() => {
    if (selected || query.trim().length < MIN_QUERY_LENGTH) {
      setResults([]);
      setStatus('idle');
      return;
    }

    // `cancelled` drops answers to searches the user has already typed past.
    let cancelled = false;
    const timer = setTimeout(async () => {
      setStatus('loading');
      try {
        const res = await api.get<{ data: PagedResponse<ClientView> }>('/api/clients', {
          params: { search: query.trim(), pageSize: 6 },
        });
        if (cancelled) return;
        setResults(res.data.data.items);
        setStatus('done');
      } catch {
        if (!cancelled) setStatus('error');
      }
    }, 300);

    return () => {
      cancelled = true;
      clearTimeout(timer);
    };
  }, [query, selected]);

  const handleType = (value: string) => {
    setQuery(value);
    if (selected) onSelect(null);
  };

  const handleQuickCreate = async () => {
    const name = query.trim();
    if (!name || creating) return;
    setCreating(true);
    try {
      const res = await api.post<{ data: Client }>('/api/clients', { name, type: 'Individual' });
      onSelect({ id: res.data.data.id, name: res.data.data.name });
      toast.success('Cliente cadastrado!');
    } catch (error) {
      toast.error(getApiErrorMessage(error, 'Erro ao cadastrar cliente'));
    } finally {
      setCreating(false);
    }
  };

  const showList = !selected && status !== 'idle';

  return (
    <div className="relative">
      <Input
        id={inputId}
        placeholder="Buscar cliente pelo nome..."
        autoComplete="off"
        value={query}
        onChange={(e) => handleType(e.target.value)}
        className="mt-1"
      />

      {showList && (
        <div className="absolute z-10 w-full bg-card border rounded-md shadow-lg mt-1 max-h-48 overflow-y-auto">
          {status === 'loading' && <p className="px-3 py-2 text-sm text-muted-foreground">Buscando...</p>}
          {status === 'error' && (
            <p className="px-3 py-2 text-sm text-destructive">Não foi possível buscar clientes. Tente de novo.</p>
          )}
          {status === 'done' && results.map((c) => (
            <button
              key={c.id}
              type="button"
              className="w-full text-left px-3 py-2 text-sm hover:bg-muted"
              onClick={() => onSelect({ id: c.id, name: c.name })}
            >
              <span className="font-medium">{c.name}</span>
              {c.phone && <span className="text-muted-foreground ml-2">{c.phone}</span>}
            </button>
          ))}
          {status === 'done' && results.length === 0 && (
            <div className="px-3 py-2">
              <p className="text-sm text-muted-foreground">Nenhum cliente encontrado.</p>
              {emptyHint && <p className="text-xs text-muted-foreground mt-1">{emptyHint}</p>}
              {allowQuickCreate && (
                <button
                  type="button"
                  className="mt-2 w-full text-left px-2 py-1.5 text-sm text-primary hover:bg-muted rounded flex items-center gap-1 disabled:opacity-50"
                  onClick={handleQuickCreate}
                  disabled={creating}
                >
                  <Plus size={14} />
                  {creating ? 'Cadastrando...' : `Cadastrar "${query.trim()}"`}
                </button>
              )}
            </div>
          )}
        </div>
      )}

      {selected && (
        <p className="text-xs text-success mt-1 flex items-center gap-1">
          <Check size={12} /> {selected.name} selecionado
        </p>
      )}
    </div>
  );
}
