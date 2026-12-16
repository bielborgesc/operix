import { isAxiosError } from 'axios';

interface ApiErrorBody {
  message?: string;
}

/** HTTP status of a failed API call, or undefined for network/unknown errors. */
export function getApiErrorStatus(error: unknown): number | undefined {
  return isAxiosError(error) ? error.response?.status : undefined;
}

/**
 * Turns any error thrown by an API call into a message the user can read.
 * Prefers the backend message; falls back to a text that explains the status.
 */
export function getApiErrorMessage(error: unknown, fallback = 'Algo deu errado. Tente novamente.'): string {
  if (!isAxiosError<ApiErrorBody>(error)) return fallback;
  if (!error.response) return 'Não foi possível falar com o servidor. Verifique sua conexão.';

  const backendMessage = error.response.data?.message;
  if (backendMessage) return backendMessage;

  switch (error.response.status) {
    case 400:
      return 'Não foi possível identificar a empresa selecionada. Recarregue a página.';
    case 403:
      return 'Você não tem acesso a esta empresa ou a esta ação.';
    case 404:
      return 'Registro não encontrado.';
    default:
      return fallback;
  }
}
