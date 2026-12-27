export interface AdminCategory {
  id: string;
  name: string;
  description: string | null;
  createdAt: string;
}

export interface CategoryRequest {
  name: string;
  description: string;
}

export interface AdminProduct {
  rowVersion: string;
  id: string;
  categoryId: string;
  name: string;
  description: string;
  sku: string;
  price: number;
  imageUrl: string | null;
  isActive: boolean;
}

export interface ProductRequest {
  categoryId: string;
  name: string;
  description: string;
  sku: string;
  price: number;
  imageUrl: string | null;
  isActive: boolean;
}

export interface PagedResponse<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
}

export interface AdminStockItem {
  productId: string;
  availableQuantity: number;
  reservedQuantity: number;
  rowVersion: string;
}

export interface UpdateStockRequest {
  availableQuantity: number;
  rowVersion?: string;
}

export interface AdminOrderSummary {
  id: string;
  userId: string;
  status: string;
  totalAmount: number;
  currency: string;
  createdAt: string;
  updatedAt: string;
  needsReview: boolean;
}

export interface AdminShippingAddress {
  fullName: string;
  street: string;
  city: string;
  postalCode: string;
  country: string;
  phoneNumber: string;
}

export interface AdminOrderItem {
  productId: string;
  productName: string;
  unitPrice: number;
  quantity: number;
  totalPrice: number;
}

export type CheckoutRecoveryPhase = 'AwaitingStock' | 'AwaitingPayment' | 'AwaitingStockCommit' | 'AwaitingStockRelease';

export interface AdminOrderDetails extends AdminOrderSummary {
  shippingAddress: AdminShippingAddress;
  failureReason: string | null;
  items: AdminOrderItem[];
  checkoutRecovery: {
    phase: CheckoutRecoveryPhase;
    paymentCancellationRequested: boolean;
    automaticAttempts: number;
    maxAutomaticAttempts: number;
    lastAttemptAt: string | null;
    needsReview: boolean;
  } | null;
}
