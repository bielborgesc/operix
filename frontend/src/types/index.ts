// Auth
export interface AuthResponse {
  accessToken: string;
  userId: string;
  userName: string;
  userEmail: string;
}

export interface UserCompany {
  company: Company;
  role: CompanyRole;
}

export interface UserProfile {
  id: string;
  name: string;
  email: string;
  phone: string | null;
  createdAt: string;
}

// Company
export interface Company {
  id: string;
  name: string;
  tradeName?: string;
  document?: string;
  segment: string;
  phone: string;
  email?: string;
  logoUrl?: string;
  address?: Address;
  businessType?: BusinessType;
  createdAt: string;
}

export interface Address {
  zipCode?: string;
  street?: string;
  number?: string;
  complement?: string;
  neighborhood?: string;
  city?: string;
  state?: string;
}

export type CompanyRole = 'Owner' | 'Partner' | 'Manager' | 'Technician';
export type MemberStatus = 'Active' | 'Invited' | 'Removed';
export type BusinessType = 'ServiceOnly' | 'ProductOnly' | 'Both';

export interface Member {
  id: string;
  /** Null while the invite is pending and the person has no account yet. */
  userId: string | null;
  /** Empty while the invite is pending. */
  userName: string;
  /** The account e-mail, or the invited e-mail while the invite is pending. */
  userEmail: string;
  role: CompanyRole;
  status: MemberStatus;
  joinedAt?: string;
}

/** Returned when an invite is created or a new link is generated. */
export interface InviteLinkResponse {
  inviteLink: string;
}

// Client
export type ClientType = 'Individual' | 'Company';

export interface Client {
  id: string;
  name: string;
  type: ClientType;
  document?: string;
  phone?: string | null;
  email?: string;
  address?: Address;
  notes?: string;
  createdAt: string;
}

/** What a technician gets from /api/clients: only clients of their own service orders. */
export interface ClientContact {
  id: string;
  name: string;
  phone: string | null;
}

/** /api/clients returns the full Client to managers and a ClientContact to technicians. */
export type ClientView = Client | ClientContact;

export interface PagedResponse<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
}

// ServiceOrder
export type ServiceOrderStatus = 'Open' | 'InProgress' | 'WaitingParts' | 'Completed' | 'Cancelled';

export interface ServiceOrder {
  id: string;
  number: string;
  clientId: string;
  clientName: string;
  assignedToId?: string;
  assignedToName?: string;
  description: string;
  internalNotes?: string;
  expectedDate?: string;
  closedAt?: string;
  /** Already subtracted from totalValue (comes from the approved quote). */
  discountAmount: number;
  totalValue: number;
  status: ServiceOrderStatus;
  services: ServiceItem[];
  parts: ServicePart[];
  statusHistory: StatusHistoryEntry[];
  createdAt: string;
  updatedAt: string;
}

export interface ServiceItem { id: string; name: string; price: number; }
export interface ServicePart { id: string; description: string; value: number; }
export interface StatusHistoryEntry { status: ServiceOrderStatus; changedBy: string; changedAt: string; }

// Quote
export type QuoteStatus = 'Draft' | 'Sent' | 'Approved' | 'Rejected' | 'Expired';
export type QuoteItemType = 'Part' | 'Service';
export type DiscountType = 'Percentage' | 'Fixed';
export type PaymentType = 'Cash' | 'Installment';

export interface Quote {
  id: string;
  number: string;
  clientId: string;
  clientName: string;
  responsibleId: string;
  responsibleName: string;
  description: string;
  clientNotes?: string;
  internalNotes?: string;
  discount: number;
  discountType: DiscountType;
  validUntil: string;
  status: QuoteStatus;
  items: QuoteItem[];
  subtotal: number;
  total: number;
  serviceOrderId?: string;
  paymentType: PaymentType;
  installmentCount: number | null;
  createdAt: string;
  updatedAt: string;
}

export interface QuoteItem {
  id: string;
  type: QuoteItemType;
  description: string;
  quantity: number;
  unitPrice: number;
  subtotal: number;
}

// Financial
export type FinancialEntryType = 'Receivable' | 'Payable';
/** Cancelled: receivable of a cancelled sale, kept for the record and left out of every total. */
export type FinancialEntryStatus = 'Open' | 'Paid' | 'Overdue' | 'PartiallyPaid' | 'Cancelled';
export type FinancialEntryOrigin = 'Manual' | 'ServiceOrder' | 'Quote' | 'Sale';

export interface FinancialEntry {
  id: string;
  type: FinancialEntryType;
  description: string;
  clientId?: string;
  clientName?: string;
  supplierName?: string;
  amount: number;
  dueDate: string;
  paidAt?: string;
  category: string;
  notes?: string;
  status: FinancialEntryStatus;
  origin: FinancialEntryOrigin;
  serviceOrderId?: string;
  quoteId?: string;
  paidAmount: number | null;
  parentEntryId: string | null;
  installmentNumber: number | null;
  totalInstallments: number | null;
  createdAt: string;
}

/** Totals of GET /api/financial/summary for the same filters as the list. */
export interface FinancialSummary {
  openAmount: number;
  receivedAmount: number;
  overdueAmount: number;
}

// Dashboard
export interface DashboardData {
  openOrders: number;
  completedTodayOrders: number;
  completedThisMonthOrders: number;
  receivableThisMonth: number;
  payableThisMonth: number;
  receivedThisMonth: number;
  paidThisMonth: number;
  recentOrders: RecentOrder[];
  cashFlow: CashFlowDay[];
  totalIncome: number;
  totalExpenses: number;
  balance: number;
}

export interface RecentOrder {
  id: string;
  number: string;
  clientName: string;
  status: ServiceOrderStatus;
  totalValue: number;
  createdAt: string;
}

export interface CashFlowDay {
  date: string;
  income: number;
  expenses: number;
}

// Settings
export interface CompanySettings {
  quoteDefaultValidityDays: number;
  quoteAutoCreateOrder: boolean;
  quoteDefaultClientNotes: string | null;
}

// API envelope
export interface ApiResponse<T> {
  success: boolean;
  message: string;
  data: T;
}

// Product / Stock (only for companies with business type ProductOnly or Both)
export interface ProductCategory {
  id: string;
  name: string;
}

export interface VariantAttribute {
  attributeValueId: string;
  attributeName: string;
  value: string;
}

export interface ProductVariant {
  id: string;
  productId: string;
  sku: string | null;
  /** Null means the product's base price. */
  priceOverride: number | null;
  stockQuantity: number;
  minStockAlert: number;
  isActive: boolean;
  attributeValues: VariantAttribute[];
}

export interface Product {
  id: string;
  categoryId: string | null;
  categoryName: string | null;
  name: string;
  description: string | null;
  basePrice: number;
  /** Not sent to technicians. */
  costPrice?: number | null;
  isActive: boolean;
  createdAt: string;
  variants: ProductVariant[];
}

export type StockMovementType = 'In' | 'Out';

export interface StockMovement {
  id: string;
  productVariantId: string;
  type: StockMovementType;
  quantity: number;
  reason: string | null;
  sourceSaleId: string | null;
  createdByUserName: string;
  createdAt: string;
}

// PDV / cash register
export type CashMovementType = 'Withdrawal' | 'Deposit';

export interface CashRegisterSession {
  id: string;
  openedByUserId: string;
  status: 'Open' | 'Closed';
  openingAmount: number;
  closingAmount: number | null;
  openedAt: string;
  closedAt: string | null;
  /** Null for technicians: the takings are management information. */
  totalSales: number | null;
  saleCount: number | null;
}

export interface CashRegisterReport {
  totalSales: number;
  saleCount: number;
  totalByCash: number;
  totalByCard: number;
  totalByPix: number;
  totalWithdrawals: number;
  totalDeposits: number;
  expectedCashBalance: number;
  declaredClosingAmount: number | null;
  difference: number | null;
}

export type SaleStatus = 'Open' | 'Completed' | 'Cancelled';
export type PaymentMethod = 'Cash' | 'CreditCard' | 'DebitCard' | 'Pix';

export interface SaleItem {
  id: string;
  productVariantId: string;
  productName: string;
  variantDescription: string | null;
  quantity: number;
  unitPrice: number;
  subtotal: number;
}

export interface SalePayment {
  id: string;
  method: PaymentMethod;
  amount: number;
}

export interface Sale {
  id: string;
  number: string;
  clientId: string | null;
  clientName: string | null;
  cashRegisterSessionId: string;
  soldByUserId: string;
  grossAmount: number;
  discountAmount: number;
  totalAmount: number;
  status: SaleStatus;
  closedAt: string | null;
  createdAt: string;
  items: SaleItem[];
  payments: SalePayment[];
}
