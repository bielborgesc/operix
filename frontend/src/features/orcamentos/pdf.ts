import api from '@/lib/axios';
import type { Quote } from '@/types';

/** Downloads the quote PDF named after its number, so the file is easy to find later. */
export async function downloadQuotePdf(quote: Pick<Quote, 'id' | 'number'>) {
  const res = await api.get(`/api/quotes/${quote.id}/pdf`, { responseType: 'blob' });
  const url = URL.createObjectURL(new Blob([res.data], { type: 'application/pdf' }));
  const link = document.createElement('a');
  link.href = url;
  link.download = `orcamento-${quote.number}.pdf`;
  link.click();
  URL.revokeObjectURL(url);
}
