import { forwardRef, type ComponentProps } from 'react';
import { Input } from '@/components/ui/input';
import { limitCents } from '@/lib/utils';

/**
 * Text input for amounts typed in pt-BR ("1.234,56"). Keeps the raw text so the
 * user can type freely (at most two digits after the comma); parse it with
 * `parseMoneyPtBR` when submitting.
 * `inputMode="decimal"` opens the numeric keypad on phones.
 */
const MoneyInput = forwardRef<HTMLInputElement, Omit<ComponentProps<typeof Input>, 'type' | 'inputMode'>>(
  ({ placeholder = '0,00', onChange, ...props }, ref) => (
    <Input
      ref={ref}
      type="text"
      inputMode="decimal"
      autoComplete="off"
      placeholder={placeholder}
      onChange={(event) => {
        event.target.value = limitCents(event.target.value);
        onChange?.(event);
      }}
      {...props}
    />
  ),
);

MoneyInput.displayName = 'MoneyInput';

export default MoneyInput;
