import { useCallback, useMemo, useState, type ReactNode } from 'react'
import {
  computeRentalDays,
  DEFAULT_RENTAL_DATES,
  extraCost,
  formatDateRangeCompact,
  formatShortDateTime,
  INITIAL_ADMIN_ORDERS,
  INITIAL_CART_ITEMS,
  INITIAL_CUSTOMER_ORDERS,
  INITIAL_FLEET_CARS,
  INITIAL_FLEET_MODELS,
  INITIAL_SAVED_CARS,
  PICKUP_LOCATIONS,
  type AdminFleetCarMock,
  type AdminFleetCarStatus,
  type AdminFleetModelMock,
  type AdminOrderMock,
  type AdminOrderStatus,
  type CartItemMock,
  type CustomerOrderMock,
  type ExtraOptionName,
  type PickupLocationId,
  type SavedCarMock,
} from '../data/mockData'
import { MockStoreContext, type MockStoreValue, type RentalDates } from './mockStoreContext'

/** Temporary client-side store for pages whose backend APIs are not implemented yet. */
export function MockStoreProvider({ children }: { children: ReactNode }) {
  const [dates, setDates] = useState<RentalDates>(DEFAULT_RENTAL_DATES)
  const [cartItems, setCartItems] = useState<CartItemMock[]>(INITIAL_CART_ITEMS)
  const [savedCars, setSavedCars] = useState<SavedCarMock[]>(INITIAL_SAVED_CARS)
  const [customerOrders, setCustomerOrders] = useState<CustomerOrderMock[]>(INITIAL_CUSTOMER_ORDERS)
  const [adminOrders, setAdminOrders] = useState<AdminOrderMock[]>(INITIAL_ADMIN_ORDERS)
  const [fleetCars, setFleetCars] = useState<AdminFleetCarMock[]>(INITIAL_FLEET_CARS)
  const [fleetModels, setFleetModels] = useState<AdminFleetModelMock[]>(INITIAL_FLEET_MODELS)

  const addToCart = useCallback(
    (item: Omit<CartItemMock, 'id'>): { ok: boolean; reason?: string } => {
      if (cartItems.length >= 3) {
        return { ok: false, reason: 'Your cart already holds 3 cars, the maximum per order.' }
      }
      const duplicate = cartItems.some((c) => c.plate === item.plate && c.from === item.from && c.to === item.to)
      if (duplicate) {
        return { ok: true }
      }
      setCartItems((prev) => [...prev, { ...item, id: `cart-${Date.now()}-${prev.length}` }])
      return { ok: true }
    },
    [cartItems],
  )

  const toggleCartExtra = useCallback((itemId: string, extra: ExtraOptionName) => {
    setCartItems((prev) =>
      prev.map((item) => {
        if (item.id !== itemId) {
          return item
        }
        const has = item.extras.includes(extra)
        return {
          ...item,
          extras: has ? item.extras.filter((e) => e !== extra) : [...item.extras, extra],
        }
      }),
    )
  }, [])

  const updateCartItemDates = useCallback((itemId: string, from: string, to: string) => {
    setCartItems((prev) => prev.map((item) => (item.id === itemId ? { ...item, from, to } : item)))
  }, [])

  const removeCartItem = useCallback((itemId: string) => {
    setCartItems((prev) => prev.filter((item) => item.id !== itemId))
  }, [])

  const isSaved = useCallback((plate: string) => savedCars.some((c) => c.plate === plate), [savedCars])

  const toggleSavedCar = useCallback((car: SavedCarMock) => {
    setSavedCars((prev) =>
      prev.some((c) => c.plate === car.plate) ? prev.filter((c) => c.plate !== car.plate) : [...prev, car],
    )
  }, [])

  const removeSavedCar = useCallback((plate: string) => {
    setSavedCars((prev) => prev.filter((c) => c.plate !== plate))
  }, [])

  const placeOrder = useCallback(
    ({ billingName, billingAddress, pickupId }: { billingName: string; billingAddress: string; pickupId: PickupLocationId }) => {
      if (cartItems.length === 0) {
        return null
      }
      const pickup = PICKUP_LOCATIONS.find((p) => p.id === pickupId) ?? PICKUP_LOCATIONS[0]!
      const orderNum = `AR-2026-000${Math.floor(150 + Math.random() * 800)}`
      const orderItems = cartItems.map((item, idx) => {
        const days = Math.max(1, computeRentalDays(item.from, item.to))
        const extrasSum = item.extras.reduce((sum, name) => sum + extraCost(name, days), 0)
        const lineTotal = days * item.dailyRate + extrasSum
        return {
          plate: item.plate,
          modelSlug: item.modelSlug,
          modelName: item.modelName,
          year: item.year,
          dateRangeShort: formatDateRangeCompact(item.from, item.to),
          fromLabel: formatShortDateTime(item.from),
          toLabel: formatShortDateTime(item.to),
          days,
          dailyRate: item.dailyRate,
          lineTotal,
          extrasSummary: item.extras.length > 0 ? `${item.extras.join(', ')}.` : 'No extras.',
          bookingRef: `BK-${orderNum.slice(-3)}${idx + 1}A`,
          image: item.image,
          silhouette: item.silhouette,
          silhouetteColor: item.silhouetteColor,
        }
      })
      const subtotal = orderItems.reduce((sum, item) => sum + item.lineTotal, 0)
      const created: CustomerOrderMock = {
        orderNumber: orderNum,
        statusLabel: 'Awaiting payment',
        chipTone: 'wait',
        tab: 'upcoming',
        summaryLine: `Placed today. Pick-up at ${pickup.name}.`,
        placedAtLabel: 'Just now',
        pickupName: pickup.name,
        pickupFee: pickup.fee,
        subtotal,
        total: subtotal + pickup.fee,
        isPaid: false,
        canCancel: true,
        billingName,
        billingAddress,
        items: orderItems,
      }
      setCustomerOrders((prev) => [created, ...prev])
      setCartItems([])
      return created
    },
    [cartItems],
  )

  const payCustomerOrder = useCallback((orderNumber: string) => {
    setCustomerOrders((prev) =>
      prev.map((order) =>
        order.orderNumber === orderNumber
          ? {
              ...order,
              statusLabel: 'Paid',
              chipTone: 'paid',
              isPaid: true,
              paidAtLabel: 'Just now, through Stripe.',
            }
          : order,
      ),
    )
  }, [])

  const cancelCustomerOrder = useCallback((orderNumber: string) => {
    setCustomerOrders((prev) =>
      prev.map((order) =>
        order.orderNumber === orderNumber
          ? {
              ...order,
              statusLabel: 'Cancelled',
              chipTone: 'no',
              tab: 'past',
              canCancel: false,
              summaryLine: `${order.summaryLine} Cancelled just now.`,
            }
          : order,
      ),
    )
  }, [])

  const updateAdminOrderStatus = useCallback((orderNumber: string, status: AdminOrderStatus) => {
    setAdminOrders((prev) =>
      prev.map((order) =>
        order.orderNumber === orderNumber
          ? { ...order, status, payment: status === 'paid' || status === 'handed' || status === 'returned' ? 'Paid' : order.payment }
          : order,
      ),
    )
  }, [])

  const updateFleetCarStatus = useCallback((plate: string, status: AdminFleetCarStatus) => {
    setFleetCars((prev) => prev.map((car) => (car.plate === plate ? { ...car, status } : car)))
  }, [])

  const toggleFleetModelInShop = useCallback((name: string) => {
    setFleetModels((prev) => prev.map((model) => (model.name === name ? { ...model, inShop: !model.inShop } : model)))
  }, [])

  const value = useMemo<MockStoreValue>(
    () => ({
      dates,
      setDates,
      cartItems,
      addToCart,
      toggleCartExtra,
      updateCartItemDates,
      removeCartItem,
      savedCars,
      isSaved,
      toggleSavedCar,
      removeSavedCar,
      customerOrders,
      placeOrder,
      payCustomerOrder,
      cancelCustomerOrder,
      adminOrders,
      updateAdminOrderStatus,
      fleetCars,
      updateFleetCarStatus,
      fleetModels,
      toggleFleetModelInShop,
    }),
    [
      dates,
      cartItems,
      addToCart,
      toggleCartExtra,
      updateCartItemDates,
      removeCartItem,
      savedCars,
      isSaved,
      toggleSavedCar,
      removeSavedCar,
      customerOrders,
      placeOrder,
      payCustomerOrder,
      cancelCustomerOrder,
      adminOrders,
      updateAdminOrderStatus,
      fleetCars,
      updateFleetCarStatus,
      fleetModels,
      toggleFleetModelInShop,
    ],
  )

  return <MockStoreContext value={value}>{children}</MockStoreContext>
}
