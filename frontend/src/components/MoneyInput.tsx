import { forwardRef, type ComponentProps } from 'react';
import { Input } from '@/components/ui/input';

/**
 * Text input for amounts typed in pt-BR ("1.234,56"). Keeps the raw text so the
 * user can type freely; parse it with `parsePtBR` when submitting.
 * `inputMode="decimal"` opens the numeric keypad on phones.
 */
const MoneyInput = forwardRef<HTMLInputElement, Omit<ComponentProps<typeof Input>, 'type' | 'inputMode'>>(
  ({ placeholder = '0,00', ...props }, ref) => (
    <Input ref={ref} type="text" inputMode="decimal" autoComplete="off" placeholder={placeholder} {...props} />
  ),
);

MoneyInput.displayName = 'MoneyInput';

export default MoneyInput;
