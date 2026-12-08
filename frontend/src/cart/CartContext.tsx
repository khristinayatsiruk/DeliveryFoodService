import { createContext, useCallback, useContext, useEffect, useMemo, useState, type ReactNode } from 'react'
import { ApiError } from '../api/client'
import { errorMessage } from '../lib/errors'
import { cartApi } from '../api/endpoints'
import type { Cart } from '../api/types'
import { useAuth } from '../auth/AuthContext'
import { useToast } from '../components/Toasts'

interface PendingReplace {
  dishId: string
  dishName: string
  quantity: number
}

interface CartState {
  cart: Cart | null
  busy: boolean
  pendingReplace: PendingReplace | null
  add: (dishId: string, dishName: string, quantity?: number) => Promise<void>
  confirmReplace: () => Promise<void>
  cancelReplace: () => void
  update: (itemId: string, quantity: number) => Promise<void>
  remove: (itemId: string) => Promise<void>
  clear: () => Promise<void>
  reload: () => Promise<void>
  setCart: (cart: Cart) => void
  quantityOf: (dishId: string) => number
}

const CartContext = createContext<CartState | null>(null)

export function CartProvider({ children }: { children: ReactNode }) {
  const { isCustomer } = useAuth()
  const toast = useToast()
  const [cart, setCart] = useState<Cart | null>(null)
  const [busy, setBusy] = useState(false)
  const [pendingReplace, setPendingReplace] = useState<PendingReplace | null>(null)

  const reload = useCallback(async () => {
    if (!isCustomer) {
      setCart(null)
      return
    }
    try {
      setCart(await cartApi.get())
    } catch {
      setCart(null)
    }
  }, [isCustomer])

  useEffect(() => {
    void reload()
  }, [reload])

  const run = useCallback(async (action: () => Promise<Cart | void>) => {
    setBusy(true)
    try {
      const result = await action()
      if (result) setCart(result)
    } catch (e) {
      toast.error(errorMessage(e, 'Не вдалося оновити кошик.'))
      throw e
    } finally {
      setBusy(false)
    }
  }, [toast])

  const add = useCallback(async (dishId: string, dishName: string, quantity = 1) => {
    setBusy(true)
    try {
      setCart(await cartApi.add(dishId, quantity))
      toast.success(`«${dishName}» додано в кошик`)
    } catch (e) {
      if (e instanceof ApiError && e.status === 409) setPendingReplace({ dishId, dishName, quantity })
      else toast.error(errorMessage(e, 'Не вдалося додати страву.'))
    } finally {
      setBusy(false)
    }
  }, [toast])

  const confirmReplace = useCallback(async () => {
    if (!pendingReplace) return
    const { dishId, dishName, quantity } = pendingReplace
    setPendingReplace(null)
    await run(() => cartApi.add(dishId, quantity, true)).catch(() => undefined)
    toast.success(`Кошик оновлено: «${dishName}»`)
  }, [pendingReplace, run, toast])

  const value = useMemo<CartState>(() => ({
    cart,
    busy,
    pendingReplace,
    add,
    confirmReplace,
    cancelReplace: () => setPendingReplace(null),
    update: (itemId, quantity) => run(() => cartApi.update(itemId, quantity)).catch(() => undefined),
    remove: itemId => run(() => cartApi.remove(itemId)).catch(() => undefined),
    clear: () => run(async () => {
      await cartApi.clear()
      return cartApi.get()
    }).catch(() => undefined),
    reload,
    setCart,
    quantityOf: dishId => cart?.items.find(i => i.dishId === dishId)?.quantity ?? 0
  }), [cart, busy, pendingReplace, add, confirmReplace, run, reload])

  return <CartContext.Provider value={value}>{children}</CartContext.Provider>
}

export function useCart() {
  const ctx = useContext(CartContext)
  if (!ctx) throw new Error('CartProvider is missing')
  return ctx
}
