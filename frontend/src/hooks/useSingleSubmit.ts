import { useCallback, useEffect, useRef } from 'react';

/**
 * Lets a save action run once until its request finishes.
 * `disabled={isPending}` alone is not enough: a fast double click fires twice
 * before React re-renders the disabled button, creating duplicates.
 */
export function useSingleSubmit(isPending: boolean) {
  const locked = useRef(false);

  useEffect(() => {
    if (!isPending) locked.current = false;
  }, [isPending]);

  return useCallback((submit: () => void) => {
    if (locked.current) return;
    locked.current = true;
    submit();
  }, []);
}
