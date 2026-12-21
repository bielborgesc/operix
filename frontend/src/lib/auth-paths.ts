/** Public pages of the sign-in flow. Each has its own address, so back/forward and links work. */
export const AUTH_PATHS = {
  login: '/login',
  register: '/cadastro',
  forgot: '/recuperar-senha',
  onboarding: '/comecar',
} as const;

export type AuthView = keyof typeof AUTH_PATHS;
