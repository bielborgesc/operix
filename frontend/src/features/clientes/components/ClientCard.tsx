import { Link } from 'react-router-dom';
import { Pencil, Trash2 } from 'lucide-react';
import Avatar from '@/components/Avatar';
import IconButton from '@/components/IconButton';
import type { Client, ClientView } from '@/types';
import { isFullClient } from '../client-form';

interface ClientCardProps {
  client: ClientView;
  canEdit: boolean;
  onEdit: (client: Client) => void;
  onDelete: (client: Client) => void;
}

/** Whole card opens the client; edit and delete sit on top of it. */
export default function ClientCard({ client, canEdit, onEdit, onDelete }: ClientCardProps) {
  const full = isFullClient(client) ? client : null;
  return (
    <li className="group relative">
      <Link
        to={`/clientes/${client.id}`}
        className="block h-full rounded-lg bg-card p-5 shadow-sm transition-shadow hover:shadow-md focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
      >
        <span className="mb-3 flex items-center gap-3 pr-20">
          <Avatar name={client.name} seed={client.id} className="h-10 w-10 shrink-0 text-sm" />
          <span className="min-w-0">
            <span className="block truncate font-semibold text-foreground">{client.name}</span>
            {full && <span className="block truncate text-xs text-muted-foreground">{full.email ?? '—'}</span>}
          </span>
        </span>
        <span className="block text-sm text-muted-foreground">{client.phone || 'Sem telefone'}</span>
        {full?.document && <span className="mt-1 block text-xs text-muted-foreground">{full.document}</span>}
      </Link>
      {canEdit && full && (
        // Always visible on touch screens; with a mouse they appear on hover or keyboard focus.
        <div className="absolute right-2 top-2 flex gap-1 transition-opacity [@media(hover:hover)]:opacity-0 [@media(hover:hover)]:group-focus-within:opacity-100 [@media(hover:hover)]:group-hover:opacity-100">
          <IconButton icon={Pencil} label={`Editar ${client.name}`} onClick={() => onEdit(full)} />
          <IconButton icon={Trash2} label={`Remover ${client.name}`} tone="destructive" onClick={() => onDelete(full)} />
        </div>
      )}
    </li>
  );
}
