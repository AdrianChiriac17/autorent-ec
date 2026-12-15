import { apiRequest } from '../../../lib/http'
import type { AdminDashboard } from '../types'

export const adminDashboardApi = {
  get: (signal?: AbortSignal) => apiRequest<AdminDashboard>('/admin/dashboard', { signal }),
}
