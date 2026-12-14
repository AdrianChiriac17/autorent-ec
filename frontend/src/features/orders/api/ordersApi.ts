import { apiRequest } from '../../../lib/http'
import type { OrderDetail, OrderStatus, PagedOrders } from '../types'

export const ordersApi = {
  list: (params: { page?: number; pageSize?: number; status?: OrderStatus } = {}, signal?: AbortSignal) => {
    const query = new URLSearchParams()
    if (params.page) query.set('page', String(params.page))
    if (params.pageSize) query.set('pageSize', String(params.pageSize))
    if (params.status) query.set('status', params.status)
    const suffix = query.size > 0 ? `?${query}` : ''
    return apiRequest<PagedOrders>(`/orders${suffix}`, { signal })
  },
  getById: (id: number, signal?: AbortSignal) =>
    apiRequest<OrderDetail>(`/orders/${id}`, { signal }),
  getByNumber: (orderNumber: string, signal?: AbortSignal) =>
    apiRequest<OrderDetail>(`/orders/by-number/${encodeURIComponent(orderNumber)}`, { signal }),
  cancel: (id: number) =>
    apiRequest<OrderDetail>(`/orders/${id}/cancel`, { method: 'POST' }),
}
