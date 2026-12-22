// Input masks: they format while the user types and accept pasted text with any punctuation.

const digits = (value: string, max: number) => value.replace(/\D/g, '').slice(0, max);

/** (11) 3333-4444 or (11) 98888-7777 */
export function maskPhone(value: string): string {
  const d = digits(value, 11);
  if (d.length <= 2) return d.length ? `(${d}` : '';
  const area = d.slice(0, 2);
  const rest = d.slice(2);
  const split = rest.length > 8 ? 5 : 4;
  return rest.length > split ? `(${area}) ${rest.slice(0, split)}-${rest.slice(split)}` : `(${area}) ${rest}`;
}

/** 000.000.000-00 */
export function maskCPF(value: string): string {
  return digits(value, 11)
    .replace(/^(\d{3})(\d)/, '$1.$2')
    .replace(/^(\d{3})\.(\d{3})(\d)/, '$1.$2.$3')
    .replace(/\.(\d{3})(\d{1,2})$/, '.$1-$2');
}

/** 00.000.000/0000-00 */
export function maskCNPJ(value: string): string {
  return digits(value, 14)
    .replace(/^(\d{2})(\d)/, '$1.$2')
    .replace(/^(\d{2})\.(\d{3})(\d)/, '$1.$2.$3')
    .replace(/\.(\d{3})(\d)/, '.$1/$2')
    .replace(/(\d{4})(\d{1,2})$/, '$1-$2');
}

/** 00000-000 */
export function maskZipCode(value: string): string {
  return digits(value, 8).replace(/^(\d{5})(\d)/, '$1-$2');
}

/** CPF or CNPJ by length, for showing a document the API stores as digits only. */
export function formatDocument(value: string): string {
  return value.replace(/\D/g, '').length > 11 ? maskCNPJ(value) : maskCPF(value);
}
