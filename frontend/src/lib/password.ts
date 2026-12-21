/**
 * Password rule of the API (backend PasswordPolicy). Checked here only to warn
 * before sending; the API is the one that enforces it.
 */
export const PASSWORD_MIN_LENGTH = 8;
export const PASSWORD_MAX_LENGTH = 128;

/** Short description of the rule, for placeholders and hints. */
export const PASSWORD_HINT = `Mínimo ${PASSWORD_MIN_LENGTH} caracteres, com ao menos 1 número`;

/** Returns what is wrong with the password, or null when the API will accept it. */
export function getPasswordProblem(password: string): string | null {
  if (password.trim().length < PASSWORD_MIN_LENGTH) return `A senha precisa ter pelo menos ${PASSWORD_MIN_LENGTH} caracteres.`;
  if (password.length > PASSWORD_MAX_LENGTH) return `A senha pode ter no máximo ${PASSWORD_MAX_LENGTH} caracteres.`;
  if (!/\d/.test(password)) return 'A senha precisa ter ao menos 1 número.';
  return null;
}
