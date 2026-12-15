import { apiRequest } from '../../../lib/http'
import type {
  AdminCar,
  AdminCarBrand,
  AdminCarModel,
  AdminCarModelImage,
  AdminCarStatus,
  AdminExtraOption,
  AdminMaintenanceBlock,
  CreateCarRequest,
  FeatureDefinitionOption,
  UpdateCarRequest,
  UpsertCarModelRequest,
  UpsertExtraOptionRequest,
} from '../types'

export const adminFleetApi = {
  listBrands: (signal?: AbortSignal) => apiRequest<AdminCarBrand[]>('/admin/car-brands', { signal }),
  createBrand: (name: string) => apiRequest<AdminCarBrand>('/admin/car-brands', { method: 'POST', body: { name } }),

  listFeatureDefinitions: (signal?: AbortSignal) =>
    apiRequest<FeatureDefinitionOption[]>('/feature-definitions', { signal }),

  listModels: (signal?: AbortSignal) => apiRequest<AdminCarModel[]>('/admin/car-models', { signal }),
  createModel: (request: UpsertCarModelRequest) =>
    apiRequest<AdminCarModel>('/admin/car-models', { method: 'POST', body: request }),
  updateModel: (id: number, request: UpsertCarModelRequest) =>
    apiRequest<AdminCarModel>(`/admin/car-models/${id}`, { method: 'PUT', body: request }),
  setModelActive: (id: number, isActive: boolean) =>
    apiRequest<AdminCarModel>(`/admin/car-models/${id}/active`, { method: 'PATCH', body: { isActive } }),

  uploadModelImage: (modelId: number, file: File, isPrimary = false) => {
    const form = new FormData()
    form.append('file', file)
    form.append('isPrimary', isPrimary ? 'true' : 'false')
    return apiRequest<AdminCarModelImage>(`/admin/car-models/${modelId}/images`, {
      method: 'POST',
      body: form,
    })
  },
  setPrimaryImage: (modelId: number, imageId: number) =>
    apiRequest<AdminCarModelImage[]>(`/admin/car-models/${modelId}/images/${imageId}/primary`, {
      method: 'PATCH',
    }),
  deleteModelImage: (modelId: number, imageId: number) =>
    apiRequest<void>(`/admin/car-models/${modelId}/images/${imageId}`, { method: 'DELETE' }),

  listCars: (signal?: AbortSignal) => apiRequest<AdminCar[]>('/admin/cars', { signal }),
  createCar: (request: CreateCarRequest) => apiRequest<AdminCar>('/admin/cars', { method: 'POST', body: request }),
  updateCar: (id: number, request: UpdateCarRequest) =>
    apiRequest<AdminCar>(`/admin/cars/${id}`, { method: 'PUT', body: request }),
  updateCarStatus: (id: number, status: AdminCarStatus) =>
    apiRequest<AdminCar>(`/admin/cars/${id}/status`, { method: 'PATCH', body: { status } }),

  listMaintenanceBlocks: (carId: number, signal?: AbortSignal) =>
    apiRequest<AdminMaintenanceBlock[]>(`/admin/cars/${carId}/maintenance-blocks`, { signal }),
  createMaintenanceBlock: (carId: number, request: { startDate: string; endDate: string; reason: string | null }) =>
    apiRequest<AdminMaintenanceBlock>(`/admin/cars/${carId}/maintenance-blocks`, { method: 'POST', body: request }),
  deleteMaintenanceBlock: (carId: number, blockId: number) =>
    apiRequest<void>(`/admin/cars/${carId}/maintenance-blocks/${blockId}`, { method: 'DELETE' }),

  listExtraOptions: (signal?: AbortSignal) => apiRequest<AdminExtraOption[]>('/admin/extra-options', { signal }),
  createExtraOption: (request: UpsertExtraOptionRequest) =>
    apiRequest<AdminExtraOption>('/admin/extra-options', { method: 'POST', body: request }),
  updateExtraOption: (id: number, request: UpsertExtraOptionRequest) =>
    apiRequest<AdminExtraOption>(`/admin/extra-options/${id}`, { method: 'PUT', body: request }),
}
