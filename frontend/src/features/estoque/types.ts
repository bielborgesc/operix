import type { Product, ProductVariant } from '@/types';

/** A variant together with the product it belongs to, for the dialogs that act on one variant. */
export interface VariantTarget {
  product: Product;
  variant: ProductVariant;
}
