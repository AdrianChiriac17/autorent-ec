import { createContext } from 'react'
import type { AddCartItemRequest, Cart, UpdateCartItemRequest } from './types'

export type CartState =
  | { status: 'idle'; cart: null; error: null }
  | { status: 'loading'; cart: Cart | null; error: null }
  | { status: 'ready'; cart: Cart; error: null }
  | { status: 'error'; cart: Cart | null; error: string }

export type CartContextValue = {
  state: CartState
  refresh: () => Promise<void>
  addItem: (request: AddCartItemRequest) => Promise<Cart>
  updateItem: (id: number, request: UpdateCartItemRequest) => Promise<Cart>
  removeItem: (id: number) => Promise<void>
  clearLocal: () => void
}

export const CartContext = createContext<CartContextValue | null>(null)
