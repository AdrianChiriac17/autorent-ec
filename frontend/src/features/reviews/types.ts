export type ModelReview = {
  id: number
  carModelId: number
  authorName: string
  rating: number
  comment: string | null
  rentalEndDate: string
}

export type ModelReviewsResponse = {
  items: ModelReview[]
  page: number
  pageSize: number
  totalCount: number
  totalPages: number
  averageRating: number | null
  reviewCount: number
  canReview: boolean
  hasReviewed: boolean
}

export type CreateReviewRequest = {
  rating: number
  comment?: string | null
}

export type AdminReview = {
  id: number
  carModelId: number
  brandName: string
  modelName: string
  userId: number
  authorName: string
  authorEmail: string
  bookingReference: string
  rating: number
  comment: string | null
  isHidden: boolean
  rentalEndDate: string
}
