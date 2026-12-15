import { apiRequest } from '../../../lib/http'

export interface StartPaymentCheckoutResponse {
  paymentId: number
  orderId: number
  orderNumber: string
  stripeSessionId: string
  checkoutUrl: string
  holdExpiresAt: string
}

export const paymentsApi = {
  startCheckout: (orderId: number) =>
    apiRequest<StartPaymentCheckoutResponse>('/payments/checkout', {
      method: 'POST',
      body: { orderId },
    }),

  redirectToCheckout: (checkoutUrl: string) => {
    window.location.assign(checkoutUrl)
  },
}
