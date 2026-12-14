import { apiRequest } from '../../../lib/http'
import type { OrderDetail } from '../../orders/types'
import type { CheckoutPreview, CheckoutPreviewRequest, PickupLocation, PlaceOrderRequest } from '../types'

export const checkoutApi = {
  listPickupLocations: (signal?: AbortSignal) =>
    apiRequest<PickupLocation[]>('/pickup-locations', { signal }),
  preview: (request: CheckoutPreviewRequest, signal?: AbortSignal) =>
    apiRequest<CheckoutPreview>('/checkout/preview', { method: 'POST', body: request, signal }),
  placeOrder: (request: PlaceOrderRequest) =>
    apiRequest<OrderDetail>('/checkout/orders', { method: 'POST', body: request }),
}
