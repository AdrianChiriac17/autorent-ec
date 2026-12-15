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

export type AdminCarBrand = {
  id: number
  name: string
  modelCount: number
}

export type FeatureDefinitionOption = {
  id: number
  name: string
  featureGroup: string
  uniquePerCar: boolean
}

export type AdminCarModelImage = {
  id: number
  imageUrl: string
  sortOrder: number
  isPrimary: boolean
}

export type AdminCarModelFeature = {
  carFeatureId: number
  featureDefinitionId: number
  name: string
  featureGroup: string
  uniquePerCar: boolean
  extraPricePerDay: number
}

export type AdminCarModel = {
  id: number
  carBrandId: number
  brandName: string
  name: string
  modelYear: number
  seats: number
  basePricePerDay: number
  description: string | null
  isActive: boolean
  carCount: number
  images: AdminCarModelImage[]
  features: AdminCarModelFeature[]
}

export type UpsertCarModelRequest = {
  carBrandId: number
  name: string
  modelYear: number
  seats: number
  basePricePerDay: number
  description: string | null
  isActive: boolean
  features: { featureDefinitionId: number; extraPricePerDay: number }[]
}

export type AdminCarStatus = 'Available' | 'InMaintenance' | 'Retired'

export type AdminCarFeature = {
  carFeatureId: number
  featureDefinitionId: number
  name: string
  featureGroup: string
  extraPricePerDay: number
}

export type AdminCar = {
  id: number
  carModelId: number
  brandName: string
  modelName: string
  modelYear: number
  vin: string
  licensePlate: string
  status: AdminCarStatus
  isActive: boolean
  dailyRate: number
  features: AdminCarFeature[]
  upcomingMaintenanceCount: number
}

export type CreateCarRequest = {
  carModelId: number
  vin: string
  licensePlate: string
  status: AdminCarStatus
  carFeatureIds: number[]
}

export type UpdateCarRequest = {
  vin: string
  licensePlate: string
  status: AdminCarStatus
  isActive: boolean
  carFeatureIds: number[]
}

export type AdminMaintenanceBlock = {
  id: number
  carId: number
  startDate: string
  endDate: string
  reason: string | null
}

export type AdminExtraOption = {
  id: number
  name: string
  price: number
  pricingType: 'Fixed' | 'PerDay'
  isActive: boolean
}

export type UpsertExtraOptionRequest = {
  name: string
  price: number
  pricingType: 'Fixed' | 'PerDay'
  isActive: boolean
}

export type AdminWeeklyRevenue = {
  weekStartUtc: string
  revenue: number
  orderCount: number
}

export type AdminCounterEvent = {
  scheduledAtUtc: string
  action: 'Pick-up' | 'Return'
  licensePlate: string
  orderNumber: string
  customerName: string
}

export type AdminTopModel = {
  carModelId: number
  modelName: string
  rentalsCount: number
  daysRented: number
  revenue: number
  averageRating: number | null
}

export type AdminDashboard = {
  generatedAtUtc: string
  totalPaidRevenue: number
  revenueLast30Days: number
  paidOrdersCount: number
  pendingOrdersCount: number
  activeRentalsCount: number
  confirmedUpcomingCount: number
  totalCarsCount: number
  availableCarsCount: number
  inMaintenanceCarsCount: number
  totalUsersCount: number
  weeklyRevenue: AdminWeeklyRevenue[]
  upcomingCounterEvents: AdminCounterEvent[]
  topModels: AdminTopModel[]
}
