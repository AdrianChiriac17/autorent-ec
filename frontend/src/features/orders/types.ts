export type OrderStatus = 'New' | 'Paid' | 'Shipped' | 'Delivered' | 'Cancelled'
export type PaymentStatus = 'Unpaid' | 'Paid' | 'Refunded'

export type OrderItemFeature = {
  carFeatureId: number
  name: string
  pricePerDay: number
}

export type OrderItemExtra = {
  extraOptionId: number
  name: string
  unitPrice: number
  pricingType: 'Fixed' | 'PerDay'
  totalPrice: number
}

export type OrderItem = {
  id: number
  carId: number
  carModelId: number
  licensePlate: string
  description: string
  imageUrl: string | null
  startDate: string
  endDate: string
  rentalDays: number
  basePricePerDay: number
  dailyRate: number
  extrasTotal: number
  lineTotal: number
  bookingReference: string | null
  reservationStatus: string | null
  features: OrderItemFeature[]
  extraOptions: OrderItemExtra[]
}

export type OrderSummary = {
  id: number
  orderNumber: string
  status: OrderStatus
  paymentStatus: PaymentStatus
  subtotal: number
  pickupFee: number
  totalAmount: number
  currency: string
  pickupLocationName: string
  createdAt: string
  canCancel: boolean
  items: OrderItem[]
}

export type OrderDetail = {
  id: number
  orderNumber: string
  status: OrderStatus
  paymentStatus: PaymentStatus
  subtotal: number
  pickupFee: number
  totalAmount: number
  currency: string
  pickupLocationId: number
  pickupLocationName: string
  pickupLocationAddress: string
  billingAddressSnapshot: string
  createdAt: string
  canCancel: boolean
  items: OrderItem[]
}

export type PagedOrders = {
  items: OrderSummary[]
  page: number
  pageSize: number
  totalCount: number
  totalPages: number
}
