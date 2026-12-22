import { isAxiosError } from 'axios';

interface ApiErrorBody {
  message?: string;
  /** Validation problems of a 400 "Dados inválidos.", as "Field: message". */
  errors?: string[];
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

  const { status, data } = error.response;
  const backendMessage = data?.message;

  switch (status) {
    case 400: {
      const firstProblem = data?.errors?.[0];
      if (firstProblem) return describeValidationError(firstProblem);
      return backendMessage ?? 'Não foi possível identificar a empresa selecionada. Recarregue a página.';
    }
    case 403:
      return backendMessage ?? 'Você não tem acesso a esta empresa ou a esta ação.';
    case 404:
      return backendMessage ?? 'Registro não encontrado.';
    case 409:
      // The mutation cache reloads every query on a 409 (see App.tsx), so the screen is already fresh.
      return `${backendMessage ?? 'Este registro mudou enquanto você editava.'} Os dados da tela foram atualizados.`;
    case 429: {
      const wait = describeWait(error.response.headers['retry-after']);
      if (wait) return `Muitas tentativas. Tente de novo em ${wait}.`;
      return backendMessage ?? 'Muitas tentativas. Aguarde alguns minutos e tente de novo.';
    }
    case 413:
      return backendMessage ?? 'O arquivo ou os dados enviados são grandes demais.';
    default:
      return backendMessage ?? fallback;
  }
}

/**
 * Turns a Retry-After header (seconds) into "40 segundos" or "3 minutos".
 * The browser only exposes the header if the API lists it in Access-Control-Expose-Headers.
 */
function describeWait(retryAfter: unknown): string | null {
  const seconds = Number(retryAfter);
  if (!Number.isFinite(seconds) || seconds <= 0) return null;
  if (seconds < 60) return `${Math.ceil(seconds)} ${Math.ceil(seconds) === 1 ? 'segundo' : 'segundos'}`;
  const minutes = Math.ceil(seconds / 60);
  return `${minutes} ${minutes === 1 ? 'minuto' : 'minutos'}`;
}

/**
 * Problems of a 400 grouped by field, so a form can show each one next to its input.
 * Keys are the API field name in lower case ("zipcode"); values are already in Portuguese.
 */
export function getApiFieldErrors(error: unknown): Record<string, string> {
  if (!isAxiosError<ApiErrorBody>(error) || error.response?.status !== 400) return {};
  const result: Record<string, string> = {};
  for (const problem of error.response.data?.errors ?? []) {
    const fieldKey = fieldKeyOf(problem);
    if (fieldKey && FIELD_LABELS[fieldKey] && !result[fieldKey]) result[fieldKey] = describeValidationError(problem);
  }
  return result;
}

function fieldKeyOf(problem: string): string {
  const separator = problem.indexOf(': ');
  const key = separator > 0 ? problem.slice(0, separator) : '';
  return key.split('.').pop()?.replace(/\[\d+\]/g, '').toLowerCase() ?? '';
}

// Field names the API reports (last segment of "Items[0].UnitPrice" or "$.items[0].unitPrice").
const FIELD_LABELS: Record<string, string> = {
  name: 'Nome', tradename: 'Nome fantasia', email: 'E-mail', phone: 'Telefone', document: 'CPF/CNPJ',
  password: 'Senha', newpassword: 'Nova senha', currentpassword: 'Senha atual',
  description: 'Descrição', notes: 'Observações', clientnotes: 'Observações para o cliente', internalnotes: 'Notas internas',
  amount: 'Valor', paidamount: 'Valor pago', price: 'Preço', unitprice: 'Preço unitário', quantity: 'Quantidade',
  discount: 'Desconto', duedate: 'Vencimento', validuntil: 'Validade', category: 'Categoria', suppliername: 'Fornecedor',
  items: 'Itens', zipcode: 'CEP', street: 'Rua', number: 'Número', complement: 'Complemento',
  neighborhood: 'Bairro', city: 'Cidade', state: 'UF', segment: 'Segmento', role: 'Papel',
  sku: 'SKU', baseprice: 'Preço de venda', costprice: 'Preço de custo', priceoverride: 'Preço da variante',
  stockquantity: 'Estoque', minstockalert: 'Estoque mínimo', reason: 'Motivo', openingamount: 'Valor inicial',
  closingamount: 'Valor contado', discountamount: 'Desconto', payments: 'Pagamentos', attributes: 'Atributos',
};

/** Rewrites one ASP.NET validation message ("Name: The Name field is required.") in plain Portuguese. */
export function describeValidationError(problem: string): string {
  const separator = problem.indexOf(': ');
  const detail = separator > 0 ? problem.slice(separator + 2) : problem;
  const fieldKey = fieldKeyOf(problem);
  const label = FIELD_LABELS[fieldKey];
  if (!label) return 'Alguns dados estão inválidos. Revise o formulário.';

  if (/required/i.test(detail)) return `Preencha o campo ${label}.`;
  if (/length/i.test(detail)) return `O campo ${label} está muito longo.`;
  if (/e-?mail/i.test(detail)) return `O campo ${label} não tem um e-mail válido.`;
  if (/between|range/i.test(detail)) return `O valor do campo ${label} está fora do limite.`;
  return `Verifique o campo ${label}.`;
}
