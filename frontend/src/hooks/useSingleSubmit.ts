import { useCallback, useEffect, useRef } from 'react';

/**
 * Lets a save action run once until its request finishes.
 * `disabled={isPending}` alone is not enough: a fast double click fires twice
 * before React re-renders the disabled button, creating duplicates.
 *
 * When `submit` returns a promise (e.g. `mutateAsync`), the lock is released as soon
 * as it settles. That also covers a request that fails before React ever renders
 * `isPending` as true, which would otherwise keep the action locked.
 */
export function useSingleSubmit(isPending: boolean) {
  const locked = useRef(false);

  useEffect(() => {
    if (!isPending) locked.current = false;
  }, [isPending]);

  return useCallback((submit: () => void | Promise<unknown>) => {
    if (locked.current) return;
    locked.current = true;
    const result = submit();
    if (result instanceof Promise) {
      // Errors are shown by the mutation's onError; here they only release the lock.
      result.catch(() => undefined).finally(() => { locked.current = false; });
    }
  }, []);
}
