import { changelog, CURRENT_VERSION } from '@/data/changelog';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { ScrollArea } from '@/components/ui/scroll-area';
import {
  Sheet,
  SheetContent,
  SheetFooter,
  SheetHeader,
  SheetTitle,
} from '@/components/ui/sheet';

interface ChangelogDrawerProps {
  isOpen: boolean;
  onClose: () => void;
}

function formatDate(dateStr: string): string {
  const [year, month, day] = dateStr.split('-');
  return `${day}/${month}/${year}`;
}

export function ChangelogDrawer({ isOpen, onClose }: ChangelogDrawerProps) {
  // Exibe versões em ordem decrescente (mais recente primeiro)
  const sorted = [...changelog].sort((a, b) => b.version.localeCompare(a.version, undefined, { numeric: true }));

  return (
    <Sheet open={isOpen} onOpenChange={(open) => { if (!open) onClose(); }}>
      <SheetContent side="right" className="w-full sm:max-w-md flex flex-col p-0">
        <SheetHeader className="px-6 pt-6 pb-4 border-b">
          <SheetTitle className="flex items-center gap-2 text-xl">
            ✨ Novidades do Operix
          </SheetTitle>
        </SheetHeader>

        <ScrollArea className="flex-1 overflow-auto">
          <div className="px-6 py-4 space-y-6">
            {sorted.map((entry) => {
              const isCurrent = entry.version === CURRENT_VERSION;
              return (
                <div
                  key={entry.version}
                  className={`rounded-lg p-4 ${isCurrent ? 'bg-primary/5 border border-primary/10' : 'bg-muted/30 border border-border/50'}`}
                >
                  {/* Cabeçalho da versão */}
                  <div className="flex items-center gap-2 mb-1">
                    <Badge
                      variant={isCurrent ? 'default' : 'secondary'}
                      className={isCurrent ? 'bg-green-600 hover:bg-green-700 text-white' : ''}
                    >
                      v{entry.version}
                    </Badge>
                    <span className="text-xs text-muted-foreground">
                      {formatDate(entry.releaseDate)}
                    </span>
                  </div>

                  {/* Título */}
                  <h3 className="font-semibold text-sm mb-3 text-foreground">
                    {entry.title}
                  </h3>

                  {/* Highlights */}
                  <ul className="space-y-2">
                    {entry.highlights.map((item, idx) => (
                      <li key={idx} className="flex gap-2 text-sm text-foreground/80 leading-relaxed">
                        <span className="mt-0.5 shrink-0 text-primary font-bold">•</span>
                        <span>{item}</span>
                      </li>
                    ))}
                  </ul>

                  {/* Improvements */}
                  {entry.improvements && entry.improvements.length > 0 && (
                    <div className="mt-3 pt-3 border-t border-border/40">
                      <p className="text-xs font-semibold text-muted-foreground mb-2">
                        🔧 Melhorias:
                      </p>
                      <ul className="space-y-1.5">
                        {entry.improvements.map((item, idx) => (
                          <li key={idx} className="flex gap-2 text-xs text-muted-foreground leading-relaxed">
                            <span className="mt-0.5 shrink-0">•</span>
                            <span>{item}</span>
                          </li>
                        ))}
                      </ul>
                    </div>
                  )}
                </div>
              );
            })}
          </div>
        </ScrollArea>

        <SheetFooter className="px-6 py-4 border-t">
          <Button onClick={onClose} className="w-full">
            Entendido
          </Button>
        </SheetFooter>
      </SheetContent>
    </Sheet>
  );
}
