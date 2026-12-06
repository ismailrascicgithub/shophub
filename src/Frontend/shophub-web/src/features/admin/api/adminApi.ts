import { apiClient } from '../../../api/apiClient';

import type {
  AdminCategory,
  AdminProduct,
  AdminStockItem,
  AdminOrderSummary,
  AdminOrderDetails,
  CategoryRequest,
  ProductRequest,
  UpdateStockRequest,
  PagedResponse,
} from '../types/admin.types';

export const adminApi = {
  // Categories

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

  // Products

  getProducts: (page: number, search = '') => {
    const params = new URLSearchParams({
      page: String(page),
      pageSize: '20',
      includeInactive: 'true',
    });

    if (search.trim()) {
      params.set('search', search.trim());
    }

    return apiClient.get<PagedResponse<AdminProduct>>(
      `/api/products?${params.toString()}`,
    );
  },

  createProduct: (request: ProductRequest) =>
    apiClient.post<AdminProduct>(
      '/api/products',
      request,
    ),

  updateProduct: (
    id: string,
    request: ProductRequest,
  ) =>
    apiClient.put<AdminProduct>(
      `/api/products/${id}`,
      request,
    ),

  deactivateProduct: (id: string) =>
    apiClient.delete<void>(
      `/api/products/${id}`,
    ),

  // Inventory

  getInventory: () =>
    apiClient.get<AdminStockItem[]>(
      '/api/inventory',
    ),

  updateStock: (
    productId: string,
    request: UpdateStockRequest,
  ) =>
    apiClient.put<AdminStockItem>(
      `/api/inventory/${productId}`,
      request,
    ),

  // Orders

  getOrders: (page: number, status = '') => {
    const params = new URLSearchParams({
      page: String(page),
      pageSize: '20',
    });

    if (status.trim()) {
      params.set('status', status.trim());
    }

    return apiClient.get<PagedResponse<AdminOrderSummary>>(
      `/api/admin/orders?${params.toString()}`,
    );
  },

  getOrder: (id: string) =>
    apiClient.get<AdminOrderDetails>(
      `/api/admin/orders/${id}`,
    ),
};