export type PagedResult<T> = {
  items: T[]
  page: number
  pageSize: number
  totalCount: number
  totalPages: number
}

export type CarBrand = {
  id: number
  name: string
  modelCount: number
}

export type FeatureGroupName = 'Engine' | 'Transmission' | 'Comfort' | 'Assistance'

export type FeatureDefinition = {
  id: number
  name: string
  featureGroup: FeatureGroupName
  uniquePerCar: boolean
}

export type ExtraOption = {
  id: number
  name: string
  price: number
  pricingType: 'Fixed' | 'PerDay'
}

export type CarModelImage = {
  id: number
  imageUrl: string
  sortOrder: number
  isPrimary: boolean
}

export type CarModelFeature = {
  carFeatureId: number
  featureDefinitionId: number
  name: string
  featureGroup: FeatureGroupName
  uniquePerCar: boolean
  extraPricePerDay: number
}

export type CarModelSummary = {
  id: number
  brandId: number
  brandName: string
  name: string
  modelYear: number
  seats: number
  basePricePerDay: number
  minDailyRate: number
  description: string | null
  primaryImageUrl: string | null
  totalCarCount: number
  availableCarCount: number
  averageRating: number | null
  reviewCount: number
}

export type CarModelDetail = {
  id: number
  brandId: number
  brandName: string
  name: string
  modelYear: number
  seats: number
  basePricePerDay: number
  description: string | null
  images: CarModelImage[]
  availableFeatures: CarModelFeature[]
  totalCarCount: number
  availableCarCount: number
  averageRating: number | null
  reviewCount: number
}

export type InstalledFeature = {
  carFeatureId: number
  featureDefinitionId: number
  name: string
  featureGroup: FeatureGroupName
  uniquePerCar: boolean
  extraPricePerDay: number
}

export type CarSummary = {
  id: number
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

export type CarDetail = {
  id: number
  carModelId: number
  brandName: string
  modelName: string
  modelYear: number
  seats: number
  modelDescription: string | null
  vin: string
  licensePlate: string
  status: string
  basePricePerDay: number
  dailyRate: number
  isAvailable: boolean
  images: CarModelImage[]
  features: InstalledFeature[]
}

export type CarModelQueryParams = {
  page?: number
  pageSize?: number
  search?: string
  brandId?: number
  minPrice?: number
  maxPrice?: number
  seats?: number
  startDate?: string
  endDate?: string
  onlyAvailable?: boolean
  featureIds?: number[]
  sort?: string
}

export type CarFilterQueryParams = {
  carModelId?: number
  featureIds?: number[]
  startDate?: string
  endDate?: string
  onlyAvailable?: boolean
}
