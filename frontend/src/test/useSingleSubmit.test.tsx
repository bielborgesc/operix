import { describe, it, expect, vi } from 'vitest';
import { renderHook } from '@testing-library/react';
import { useSingleSubmit } from '@/hooks/useSingleSubmit';

describe('useSingleSubmit', () => {
  it('ignora o segundo clique antes de a requisição terminar e libera depois', () => {
    const save = vi.fn();
    const { result, rerender } = renderHook(({ pending }) => useSingleSubmit(pending), { initialProps: { pending: false } });

    result.current(save);
    result.current(save);
    expect(save).toHaveBeenCalledTimes(1);

    rerender({ pending: true });
    rerender({ pending: false });
    result.current(save);
    expect(save).toHaveBeenCalledTimes(2);
  });

  it('libera quando a promessa termina, mesmo se isPending nunca chegou a true', async () => {
    const failing = vi.fn(() => Promise.reject(new Error('offline')));
    const { result } = renderHook(() => useSingleSubmit(false));

    result.current(failing);
    result.current(failing);
    expect(failing).toHaveBeenCalledTimes(1);

    await vi.waitFor(() => {
      result.current(failing);
      expect(failing).toHaveBeenCalledTimes(2);
    });
  });
});
