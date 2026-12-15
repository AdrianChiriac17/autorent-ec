import { apiRequest } from '../../../lib/http'
import type { AdminOrderSummary, OrderStatusValue, PagedResult } from '../types'

export const adminOrdersApi = {
  list: (
    params: { page: number; pageSize: number; status?: OrderStatusValue; search?: string },
    signal?: AbortSignal,
  ) => {
    const query = new URLSearchParams({
      page: String(params.page),
      pageSize: String(params.pageSize),
    })
    if (params.status) {
      query.set('status', params.status)
    }
    if (params.search) {
      query.set('search', params.search)
    }
    return apiRequest<PagedResult<AdminOrderSummary>>(`/admin/orders?${query}`, { signal })
  },

  updateStatus: (id: number, status: OrderStatusValue) =>
    apiRequest<AdminOrderSummary>(`/admin/orders/${id}/status`, {
      method: 'PATCH',
      body: { status },
    }),
}
