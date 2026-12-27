import { apiClient } from '../../../api/apiClient';

import type {
  AdminCategory,
  AdminProduct,
  AdminStockItem,
  AdminOrderSummary,
  AdminOrderDetails,
  CheckoutRecoveryPhase,
  CategoryRequest,
  ProductRequest,
  UpdateStockRequest,
  PagedResponse,
} from '../types/admin.types';

export const adminApi = {
  // ==========================================
  // Categories
  // ==========================================

  getCategories: () =>
    apiClient.get<AdminCategory[]>(
      '/api/categories',
    ),

  createCategory: (request: CategoryRequest) =>
    apiClient.post<AdminCategory>(
      '/api/categories',
      request,
    ),

  updateCategory: (
    id: string,
    request: CategoryRequest,
  ) =>
    apiClient.put<AdminCategory>(
      `/api/categories/${id}`,
      request,
    ),

  deleteCategory: (id: string) =>
    apiClient.delete<void>(
      `/api/categories/${id}`,
    ),

  // ==========================================
  // Products
  // ==========================================

  getProducts: (page: number, search = '') => {
    const params = new URLSearchParams({
      page: String(page),
      pageSize: '20',
    });

    if (search.trim()) {
      params.set('search', search.trim());
    }

    return apiClient.get<PagedResponse<AdminProduct>>(
      `/api/admin/products?${params.toString()}`,
    );
  },

  createProduct: (request: ProductRequest) =>
    apiClient.post<AdminProduct>(
      '/api/products',
      request,
    ),

  updateProduct: (
    id: string,
    request: ProductRequest & { rowVersion: string },
  ) =>
    apiClient.put<AdminProduct>(
      `/api/products/${id}`,
      request,
    ),

  deactivateProduct: ({ id, rowVersion }: AdminProduct) =>
    apiClient.delete<void>(
      `/api/products/${id}?rowVersion=${encodeURIComponent(rowVersion)}`,
    ),

  // ==========================================
  // Inventory
  // ==========================================

  getInventory: async (): Promise<AdminStockItem[]> => {
    const items: AdminStockItem[] = [];

    const loadedProductIds = new Set<string>();

    let page = 1;
    const pageSize = 20;

    while (true) {
      const params = new URLSearchParams({
        page: String(page),
        pageSize: String(pageSize),
      });

      const response = await apiClient.get<
        PagedResponse<AdminStockItem>
      >(`/api/inventory?${params.toString()}`);

      if (!Array.isArray(response?.items)) {
        throw new Error(
          'Invalid inventory response: expected an items array.',
        );
      }

      if (
        !Number.isInteger(response.totalCount) ||
        response.totalCount < 0
      ) {
        throw new Error(
          'Invalid inventory response: invalid total count.',
        );
      }

      for (const item of response.items) {
        if (loadedProductIds.has(item.productId)) {
          throw new Error(
            'Inventory pagination returned duplicate products.',
          );
        }

        loadedProductIds.add(item.productId);
        items.push(item);
      }

      if (items.length >= response.totalCount) {
        break;
      }

      if (response.items.length === 0) {
        throw new Error(
          'Inventory pagination returned incomplete data.',
        );
      }

      page++;
    }

    return items;
  },

  updateStock: (
    productId: string,
    request: UpdateStockRequest,
  ) =>
    apiClient.put<AdminStockItem>(
      `/api/inventory/${productId}`,
      request,
    ),

  // ==========================================
  // Orders
  // ==========================================

  getOrders: (page: number, status = '') => {
    const params = new URLSearchParams({
      page: String(page),
      pageSize: '20',
    });

    if (status.trim()) {
      params.set('status', status.trim());
    }

    return apiClient.get<
      PagedResponse<AdminOrderSummary>
    >(`/api/admin/orders?${params.toString()}`);
  },

  getOrder: (id: string) =>
    apiClient.get<AdminOrderDetails>(
      `/api/admin/orders/${id}`,
    ),

  cancelOrder: (id: string, phase: CheckoutRecoveryPhase) =>
    apiClient.post<void>(`/api/admin/orders/${id}/cancel?phase=${phase}`, undefined),

  retryCheckout: (id: string, phase: CheckoutRecoveryPhase) =>
    apiClient.post<void>(`/api/admin/orders/${id}/retry-checkout/${phase}`, undefined),
};
