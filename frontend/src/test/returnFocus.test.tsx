import { describe, it, expect } from 'vitest';
import { useState } from 'react';
import { render, screen, fireEvent, waitFor } from '@testing-library/react';
import { Dialog, DialogContent, DialogDescription, DialogTitle } from '@/components/ui/dialog';

/** A dialog opened by state (no Radix Trigger), like the form dialogs of the app. */
function Screen() {
  const [open, setOpen] = useState(false);
  return (
    <>
      <button type="button" onClick={() => setOpen(true)}>Editar cliente</button>
      <Dialog open={open} onOpenChange={setOpen}>
        <DialogContent>
          <DialogTitle>Editar</DialogTitle>
          <DialogDescription>Formulário</DialogDescription>
          <input aria-label="Nome" />
        </DialogContent>
      </Dialog>
    </>
  );
}

describe('diálogos', () => {
  it('devolvem o foco ao botão que os abriu depois do Esc', async () => {
    render(<Screen />);
    const opener = screen.getByRole('button', { name: 'Editar cliente' });
    opener.focus();
    fireEvent.click(opener);
    await screen.findByRole('dialog');

    fireEvent.keyDown(document.activeElement ?? document.body, { key: 'Escape' });

    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument());
    expect(opener).toHaveFocus();
  });
});
