/** aria props that tie an input to the error rendered by <Field> with the same id. */
export function fieldErrorProps(id: string, error?: string) {
  return { 'aria-invalid': error ? true : undefined, 'aria-describedby': error ? `${id}-error` : undefined } as const;
}
