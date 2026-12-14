import { useCallback, useEffect, useMemo, useState, type ReactNode } from 'react'
import { ApiError } from '../../lib/http'
import { useAuth } from '../auth/hooks/useAuth'
import { cartApi } from './api/cartApi'
import { CartContext, type CartContextValue, type CartState } from './CartContext'
import type { AddCartItemRequest, Cart, UpdateCartItemRequest } from './types'

/**
 * Keeps the authenticated user's persistent cart in sync with the backend API.
 * Derives an empty idle state automatically whenever the user is logged out.
 */
export function CartProvider({ children }: { children: ReactNode }) {
  const { state: auth } = useAuth()
  const authUserId = auth.status === 'authenticated' ? auth.user.id : null
  const [loadedForUserId, setLoadedForUserId] = useState<number | null>(null)
  const [cart, setCart] = useState<Cart | null>(null)
  const [error, setError] = useState<string | null>(null)

  const fetchCart = useCallback(async (userId: number, signal?: AbortSignal) => {
    try {
      const next = await cartApi.get(signal)
      setCart(next)
      setError(null)
      setLoadedForUserId(userId)
    } catch (err: unknown) {
      if (err instanceof DOMException && err.name === 'AbortError') {
        return
      }
      setError(err instanceof ApiError ? err.message : 'Could not load your cart.')
      setLoadedForUserId(userId)
    }
  }, [])

  useEffect(() => {
    if (authUserId === null) {
      return
    }
    const controller = new AbortController()
    cartApi
      .get(controller.signal)
      .then((next) => {
        setCart(next)
        setError(null)
        setLoadedForUserId(authUserId)
      })
      .catch((err: unknown) => {
        if (err instanceof DOMException && err.name === 'AbortError') {
          return
        }
        setError(err instanceof ApiError ? err.message : 'Could not load your cart.')
        setLoadedForUserId(authUserId)
      })
    return () => controller.abort()
  }, [authUserId])

  const state = useMemo<CartState>(() => {
    if (authUserId === null) {
      return { status: 'idle', cart: null, error: null }
    }
    if (loadedForUserId !== authUserId) {
      return { status: 'loading', cart: null, error: null }
    }
    if (error && !cart) {
      return { status: 'error', cart: null, error }
    }
    return cart ? { status: 'ready', cart, error: null } : { status: 'loading', cart: null, error: null }
  }, [authUserId, loadedForUserId, cart, error])

  const refresh = useCallback(async () => {
    if (authUserId === null) return
    await fetchCart(authUserId)
  }, [authUserId, fetchCart])

  const addItem = useCallback(
    async (request: AddCartItemRequest): Promise<Cart> => {
      const updated = await cartApi.addItem(request)
      setCart(updated)
      setError(null)
      if (authUserId !== null) setLoadedForUserId(authUserId)
      return updated
    },
    [authUserId],
  )

  const updateItem = useCallback(
    async (id: number, request: UpdateCartItemRequest): Promise<Cart> => {
      const updated = await cartApi.updateItem(id, request)
      setCart(updated)
      setError(null)
      if (authUserId !== null) setLoadedForUserId(authUserId)
      return updated
    },
    [authUserId],
  )

  const removeItem = useCallback(
    async (id: number): Promise<void> => {
      await cartApi.removeItem(id)
      const fresh = await cartApi.get()
      setCart(fresh)
      setError(null)
      if (authUserId !== null) setLoadedForUserId(authUserId)
    },
    [authUserId],
  )

  const clearLocal = useCallback(() => {
    setCart((current) => (current ? { ...current, items: [], subtotal: 0, allAvailable: true } : null))
  }, [])

  const value = useMemo<CartContextValue>(
    () => ({ state, refresh, addItem, updateItem, removeItem, clearLocal }),
    [state, refresh, addItem, updateItem, removeItem, clearLocal],
  )

  return <CartContext value={value}>{children}</CartContext>
}
