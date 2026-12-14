import { apiRequest } from '../../../lib/http'
import type { AddCartItemRequest, Cart, UpdateCartItemRequest } from '../types'

export const cartApi = {
  get: (signal?: AbortSignal) => apiRequest<Cart>('/cart', { signal }),
  addItem: (request: AddCartItemRequest) =>
    apiRequest<Cart>('/cart/items', { method: 'POST', body: request }),
  updateItem: (id: number, request: UpdateCartItemRequest) =>
    apiRequest<Cart>(`/cart/items/${id}`, { method: 'PUT', body: request }),
  removeItem: (id: number) =>
    apiRequest<void>(`/cart/items/${id}`, { method: 'DELETE' }),
}
