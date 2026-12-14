import { useContext } from 'react'
import { MockStoreContext } from './mockStoreContext'

export function useMockStore() {
  const value = useContext(MockStoreContext)
  if (!value) {
    throw new Error('useMockStore must be used inside MockStoreProvider')
  }
  return value
}
