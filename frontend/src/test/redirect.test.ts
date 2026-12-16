import { describe, it, expect } from 'vitest';
import { loginPathFor, safeNextPath } from '@/lib/redirect';

describe('safeNextPath', () => {
  it('aceita caminhos internos', () => {
    expect(safeNextPath('/invite?token=abc')).toBe('/invite?token=abc');
  });

  it('recusa endereços externos', () => {
    expect(safeNextPath('https://exemplo.invalid')).toBeNull();
    expect(safeNextPath('//exemplo.invalid')).toBeNull();
    expect(safeNextPath('/\\exemplo.invalid')).toBeNull();
    expect(safeNextPath(null)).toBeNull();
  });
});

describe('loginPathFor', () => {
  it('codifica o caminho de volta', () => {
    expect(loginPathFor('/invite?token=a&b', 'register')).toBe('/login?next=%2Finvite%3Ftoken%3Da%26b&view=register');
  });
});
