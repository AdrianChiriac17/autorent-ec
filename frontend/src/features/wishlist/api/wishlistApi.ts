import { apiRequest } from '../../../lib/http'
import type { WishlistItem } from '../types'

export const wishlistApi = {
  list(dates?: { startDate?: string; endDate?: string }, signal?: AbortSignal): Promise<WishlistItem[]> {
    const params = new URLSearchParams()
    if (dates?.startDate) params.set('startDate', dates.startDate)
    if (dates?.endDate) params.set('endDate', dates.endDate)
    const qs = params.toString()
    return apiRequest<WishlistItem[]>(`/wishlist${qs ? `?${qs}` : ''}`, { signal })
  },

  add(carId: number): Promise<WishlistItem> {
    return apiRequest<WishlistItem>('/wishlist', {
      method: 'POST',
      body: { carId },
    })
  },

  remove(carId: number): Promise<void> {
    return apiRequest<void>(`/wishlist/${carId}`, { method: 'DELETE' })
  },
}
