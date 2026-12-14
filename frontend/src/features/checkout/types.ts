import type { CartItem } from '../cart/types'

export type PickupLocation = {
  id: number
  name: string
  address: string
  fee: number
}

export type BillingAddressInput = {
  fullName: string
  addressLine: string
  city: string
  county: string
  postalCode: string
  country?: string
  phone?: string
}

export type CheckoutPreviewRequest = {
  pickupLocationId: number
}

export type CheckoutPreview = {
  items: CartItem[]
  pickupLocation: PickupLocation
  subtotal: number
  pickupFee: number
  totalAmount: number
  currency: string
  allAvailable: boolean
}

export type PlaceOrderRequest = {
  pickupLocationId: number
  billingAddress: BillingAddressInput
  saveAddressToProfile: boolean
  deliveryAddress?: string
}
