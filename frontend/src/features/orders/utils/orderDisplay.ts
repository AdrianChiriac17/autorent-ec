import type { ChipTone } from '../../../components/StatusChip'
import type { OrderStatus } from '../types'

export type OrderTab = 'upcoming' | 'road' | 'past'

export function getOrderStatusDisplay(status: OrderStatus): {
  label: string
  tone: ChipTone
  tab: OrderTab
} {
  switch (status) {
    case 'New':
      return { label: 'Awaiting payment', tone: 'wait', tab: 'upcoming' }
    case 'Paid':
      return { label: 'Paid', tone: 'paid', tab: 'upcoming' }
    case 'Shipped':
      return { label: 'On the road', tone: 'road', tab: 'road' }
    case 'Delivered':
      return { label: 'Returned', tone: 'default', tab: 'past' }
    case 'Cancelled':
      return { label: 'Cancelled', tone: 'no', tab: 'past' }
  }
}
