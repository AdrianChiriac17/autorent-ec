export type ExtraOption = {
  id: number
  name: string
  price: number
  pricingType: 'Fixed' | 'PerDay'
}

export type CartItemFeature = {
  carFeatureId: number
  name: string
  pricePerDay: number
}

export type CartItemExtra = {
  extraOptionId: number
  name: string
  unitPrice: number
  pricingType: 'Fixed' | 'PerDay'
  totalPrice: number
}

export type CartItem = {
  id: number
  carId: number
  carModelId: number
  brandName: string
  modelName: string
  modelYear: number
  licensePlate: string
  imageUrl: string | null
  startDate: string
  endDate: string
  rentalDays: number
  basePricePerDay: number
  dailyRate: number
  extrasTotal: number
  lineTotal: number
  isAvailable: boolean
  unavailableReason: string | null
  features: CartItemFeature[]
  extraOptions: CartItemExtra[]
}

export type Cart = {
  items: CartItem[]
  maxItems: number
  subtotal: number
  currency: string
  allAvailable: boolean
  availableExtraOptions: ExtraOption[]
}

export type AddCartItemRequest = {
  carId: number
  startDate: string
  endDate: string
  extraOptionIds?: number[]
}

export type UpdateCartItemRequest = {
  startDate: string
  endDate: string
  extraOptionIds: number[]
}
