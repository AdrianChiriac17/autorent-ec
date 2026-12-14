import { createContext } from 'react'
import type {
  AdminFleetCarMock,
  AdminFleetCarStatus,
  AdminFleetModelMock,
  AdminOrderMock,
  AdminOrderStatus,
  CartItemMock,
  CustomerOrderMock,
  ExtraOptionName,
  PickupLocationId,
  SavedCarMock,
} from '../data/mockData'

export type RentalDates = {
  from: string
  to: string
}

export type MockStoreValue = {
  dates: RentalDates
  setDates: (next: RentalDates) => void
  cartItems: CartItemMock[]
  addToCart: (item: Omit<CartItemMock, 'id'>) => { ok: boolean; reason?: string }
  toggleCartExtra: (itemId: string, extra: ExtraOptionName) => void
  updateCartItemDates: (itemId: string, from: string, to: string) => void
  removeCartItem: (itemId: string) => void
  savedCars: SavedCarMock[]
  isSaved: (plate: string) => boolean
  toggleSavedCar: (car: SavedCarMock) => void
  removeSavedCar: (plate: string) => void
  customerOrders: CustomerOrderMock[]
  placeOrder: (input: {
    billingName: string
    billingAddress: string
    pickupId: PickupLocationId
  }) => CustomerOrderMock | null
  payCustomerOrder: (orderNumber: string) => void
  cancelCustomerOrder: (orderNumber: string) => void
  adminOrders: AdminOrderMock[]
  updateAdminOrderStatus: (orderNumber: string, status: AdminOrderStatus) => void
  fleetCars: AdminFleetCarMock[]
  updateFleetCarStatus: (plate: string, status: AdminFleetCarStatus) => void
  fleetModels: AdminFleetModelMock[]
  toggleFleetModelInShop: (name: string) => void
}

export const MockStoreContext = createContext<MockStoreValue | null>(null)
