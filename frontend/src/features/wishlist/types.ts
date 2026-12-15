import type { InstalledFeature } from '../catalog/types'

export type WishlistItem = {
  carId: number
  carModelId: number
  brandName: string
  modelName: string
  modelYear: number
  seats: number
  licensePlate: string
  status: string
  basePricePerDay: number
  dailyRate: number
  isAvailable: boolean
  primaryImageUrl: string | null
  features: InstalledFeature[]
}
