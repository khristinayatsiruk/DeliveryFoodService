import { useCallback, useEffect, useState } from 'react'
import { favoritesApi } from '../api/endpoints'
import type { RestaurantSummary } from '../api/types'
import { useAuth } from '../auth/AuthContext'
import { useToast } from '../components/Toasts'
import { errorMessage } from './errors'

export function useFavorites() {
  const { isCustomer } = useAuth()
  const toast = useToast()
  const [ids, setIds] = useState<Set<string>>(new Set())

  useEffect(() => {
    if (!isCustomer) {
      setIds(new Set())
      return
    }
    favoritesApi.ids().then(list => setIds(new Set(list))).catch(() => setIds(new Set()))
  }, [isCustomer])

  const toggle = useCallback(async (restaurant: Pick<RestaurantSummary, 'id' | 'name'>) => {
    const wasFavorite = ids.has(restaurant.id)
    setIds(prev => {
      const next = new Set(prev)
      if (wasFavorite) next.delete(restaurant.id)
      else next.add(restaurant.id)
      return next
    })
    try {
      if (wasFavorite) await favoritesApi.remove(restaurant.id)
      else await favoritesApi.add(restaurant.id)
      toast.show(wasFavorite ? `«${restaurant.name}» прибрано з улюблених` : `«${restaurant.name}» в улюблених`)
    } catch (e) {
      setIds(prev => {
        const next = new Set(prev)
        if (wasFavorite) next.add(restaurant.id)
        else next.delete(restaurant.id)
        return next
      })
      toast.error(errorMessage(e))
    }
  }, [ids, toast])

  return { enabled: isCustomer, isFavorite: (id: string) => ids.has(id), toggle }
}
