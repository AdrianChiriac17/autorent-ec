import { apiRequest } from '../../../lib/http'
import type { PagedResult } from '../../admin/types'
import type { AdminReview, CreateReviewRequest, ModelReview, ModelReviewsResponse } from '../types'

export const reviewsApi = {
  listForModel(
    carModelId: number,
    query?: { page?: number; pageSize?: number },
    signal?: AbortSignal,
  ): Promise<ModelReviewsResponse> {
    const params = new URLSearchParams()
    if (query?.page) params.set('page', String(query.page))
    if (query?.pageSize) params.set('pageSize', String(query.pageSize))
    const qs = params.toString()
    return apiRequest<ModelReviewsResponse>(`/car-models/${carModelId}/reviews${qs ? `?${qs}` : ''}`, { signal })
  },

  createForModel(carModelId: number, request: CreateReviewRequest): Promise<ModelReview> {
    return apiRequest<ModelReview>(`/car-models/${carModelId}/reviews`, {
      method: 'POST',
      body: request,
    })
  },

  listAdmin(
    query: { page?: number; pageSize?: number; isHidden?: boolean; search?: string },
    signal?: AbortSignal,
  ): Promise<PagedResult<AdminReview>> {
    const params = new URLSearchParams()
    if (query.page) params.set('page', String(query.page))
    if (query.pageSize) params.set('pageSize', String(query.pageSize))
    if (query.isHidden !== undefined) params.set('isHidden', String(query.isHidden))
    if (query.search) params.set('search', query.search)
    const qs = params.toString()
    return apiRequest<PagedResult<AdminReview>>(`/admin/reviews${qs ? `?${qs}` : ''}`, { signal })
  },

  setVisibility(id: number, isHidden: boolean): Promise<AdminReview> {
    return apiRequest<AdminReview>(`/admin/reviews/${id}/visibility`, {
      method: 'PATCH',
      body: { isHidden },
    })
  },
}
