export type AdminUser = {
  id: number
  email: string
  fullName: string
  phone: string | null
  city: string | null
  isAdmin: boolean
  isAccountActive: boolean
}

export type PagedResult<T> = {
  items: T[]
  page: number
  pageSize: number
  totalCount: number
  totalPages: number
}

export type UpdateUserAccessRequest = {
  isAdmin?: boolean
  isAccountActive?: boolean
}

export type OrderStatusValue = 'New' | 'Paid' | 'Shipped' | 'Delivered' | 'Cancelled'

export type AdminOrderItem = {
  id: number
  carId: number
  licensePlate: string
  description: string
  startDate: string
  endDate: string
  lineTotal: number
  bookingReference: string | null
  reservationStatus: string | null
}

export type AdminOrderSummary = {
  id: number
  orderNumber: string
  userId: number
  customerName: string
  customerEmail: string
  status: OrderStatusValue
  paymentStatus: string
  totalAmount: number
  currency: string
  pickupLocationName: string
  createdAt: string
  allowedNextStatuses: OrderStatusValue[]
  items: AdminOrderItem[]
}
