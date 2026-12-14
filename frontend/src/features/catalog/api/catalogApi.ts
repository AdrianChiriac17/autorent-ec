import { apiRequest } from '../../../lib/http'
import type {
  CarBrand,
  CarDetail,
  CarFilterQueryParams,
  CarModelDetail,
  CarModelQueryParams,
  CarModelSummary,
  CarSummary,
  ExtraOption,
  FeatureDefinition,
  PagedResult,
} from '../types'

function buildQuery(entries: Array<[string, string | number | boolean | undefined]>): string {
  const params = new URLSearchParams()
  for (const [key, value] of entries) {
    if (value !== undefined && value !== '' && value !== false) {
      params.set(key, String(value))
    }
  }
  const serialized = params.toString()
  return serialized ? `?${serialized}` : ''
}

export const catalogApi = {
  listBrands(signal?: AbortSignal): Promise<CarBrand[]> {
    return apiRequest<CarBrand[]>('/car-brands', { signal })
  },

  listFeatureDefinitions(signal?: AbortSignal): Promise<FeatureDefinition[]> {
    return apiRequest<FeatureDefinition[]>('/feature-definitions', { signal })
  },

  listExtraOptions(signal?: AbortSignal): Promise<ExtraOption[]> {
    return apiRequest<ExtraOption[]>('/extra-options', { signal })
  },

  listModels(query: CarModelQueryParams, signal?: AbortSignal): Promise<PagedResult<CarModelSummary>> {
    const qs = buildQuery([
      ['page', query.page],
      ['pageSize', query.pageSize],
      ['search', query.search?.trim() || undefined],
      ['brandId', query.brandId],
      ['minPrice', query.minPrice],
      ['maxPrice', query.maxPrice],
      ['seats', query.seats],
      ['startDate', query.startDate],
      ['endDate', query.endDate],
      ['onlyAvailable', query.onlyAvailable],
      ['featureIds', query.featureIds && query.featureIds.length > 0 ? query.featureIds.join(',') : undefined],
      ['sort', query.sort],
    ])
    return apiRequest<PagedResult<CarModelSummary>>(`/car-models${qs}`, { signal })
  },

  getModel(id: number, dates?: { startDate?: string; endDate?: string }, signal?: AbortSignal): Promise<CarModelDetail> {
    const qs = buildQuery([
      ['startDate', dates?.startDate],
      ['endDate', dates?.endDate],
    ])
    return apiRequest<CarModelDetail>(`/car-models/${id}${qs}`, { signal })
  },

  listCars(query: CarFilterQueryParams, signal?: AbortSignal): Promise<CarSummary[]> {
    const qs = buildQuery([
      ['carModelId', query.carModelId],
      ['featureIds', query.featureIds && query.featureIds.length > 0 ? query.featureIds.join(',') : undefined],
      ['startDate', query.startDate],
      ['endDate', query.endDate],
      ['onlyAvailable', query.onlyAvailable],
    ])
    return apiRequest<CarSummary[]>(`/cars${qs}`, { signal })
  },

  getCar(id: number, dates?: { startDate?: string; endDate?: string }, signal?: AbortSignal): Promise<CarDetail> {
    const qs = buildQuery([
      ['startDate', dates?.startDate],
      ['endDate', dates?.endDate],
    ])
    return apiRequest<CarDetail>(`/cars/${id}${qs}`, { signal })
  },

  getCarByPlate(plate: string, dates?: { startDate?: string; endDate?: string }, signal?: AbortSignal): Promise<CarDetail> {
    const qs = buildQuery([
      ['startDate', dates?.startDate],
      ['endDate', dates?.endDate],
    ])
    return apiRequest<CarDetail>(`/cars/by-plate/${encodeURIComponent(plate)}${qs}`, { signal })
  },
}
