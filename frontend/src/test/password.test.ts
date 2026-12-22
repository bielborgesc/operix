import { describe, it, expect } from 'vitest';
import { getPasswordProblem } from '@/lib/password';

describe('getPasswordProblem', () => {
  it('segue a regra da API: 8 caracteres e ao menos 1 número', () => {
    expect(getPasswordProblem('abc123')).toBe('A senha precisa ter pelo menos 8 caracteres.');
    expect(getPasswordProblem('abcdefgh')).toBe('A senha precisa ter ao menos 1 número.');
    expect(getPasswordProblem('abcdefg1')).toBeNull();
  });
});
