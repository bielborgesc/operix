import { useRef } from 'react';

type FocusHandler = (event: Event) => void;

/**
 * Radix gives the focus back only to its own Trigger. Our dialogs are opened from list
 * buttons and menus instead, so this remembers what had the focus when the dialog opened
 * and returns to it on close (Esc, Cancel or the X).
 */
export function useReturnFocus(onOpenAutoFocus?: FocusHandler, onCloseAutoFocus?: FocusHandler) {
  const opener = useRef<HTMLElement | null>(null);
  return {
    onOpenAutoFocus: (event: Event) => {
      opener.current = document.activeElement instanceof HTMLElement ? document.activeElement : null;
      onOpenAutoFocus?.(event);
    },
    onCloseAutoFocus: (event: Event) => {
      onCloseAutoFocus?.(event);
      const target = opener.current;
      if (event.defaultPrevented || !target?.isConnected || target === document.body) return;
      event.preventDefault();
      target.focus();
    },
  };
}
