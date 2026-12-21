import { useRef, useState } from 'react';
import { Check, Copy } from 'lucide-react';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';

interface InviteLinkFieldProps {
  link: string;
  /** Accessible name of the read-only field, e.g. "Link do convite para ana@exemplo.com". */
  label: string;
}

/** Read-only invite link with a copy button. Falls back to selecting the text when the clipboard is blocked. */
export default function InviteLinkField({ link, label }: InviteLinkFieldProps) {
  const inputRef = useRef<HTMLInputElement>(null);
  const [copied, setCopied] = useState(false);

  const copy = async () => {
    try {
      await navigator.clipboard.writeText(link);
      setCopied(true);
      setTimeout(() => setCopied(false), 2000);
    } catch {
      // Clipboard needs a secure context and permission; selecting lets the user copy by hand.
      inputRef.current?.select();
    }
  };

  return (
    <div className="flex gap-2">
      <Input
        ref={inputRef}
        readOnly
        value={link}
        aria-label={label}
        onFocus={(e) => e.target.select()}
        className="font-mono text-xs"
      />
      <Button type="button" variant="outline" onClick={copy} className="shrink-0">
        {copied ? <Check size={14} className="mr-1" /> : <Copy size={14} className="mr-1" />}
        {copied ? 'Copiado' : 'Copiar link'}
      </Button>
    </div>
  );
}

/** Shown while e-mail delivery is not configured: the owner has to send the link. */
export function InviteLinkHint() {
  return (
    <p className="text-sm text-muted-foreground">
      O envio de convites por e-mail ainda não está configurado. Copie o link e mande para a pessoa
      (por WhatsApp, por exemplo). Ela entra ou cria a conta com o e-mail convidado. O link vale por 3 dias.
    </p>
  );
}
