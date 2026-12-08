import type { DeliveryType, OrderStatus, PaymentType } from '../api/types'

const money = new Intl.NumberFormat('uk-UA', { style: 'currency', currency: 'UAH', maximumFractionDigits: 2, minimumFractionDigits: 0 })
const dateTime = new Intl.DateTimeFormat('uk-UA', { day: 'numeric', month: 'short', hour: '2-digit', minute: '2-digit' })
const time = new Intl.DateTimeFormat('uk-UA', { hour: '2-digit', minute: '2-digit' })

export const formatMoney = (value: number) => money.format(value)
export const formatDateTime = (value: string) => dateTime.format(new Date(value))
export const formatTime = (value: string) => time.format(new Date(value))
export const formatHours = (value: string) => value.slice(0, 5)
export const shortId = (id: string) => id.replaceAll('-', '').slice(0, 8).toUpperCase()

export const statusLabels: Record<OrderStatus, string> = {
  Created: 'Оформлено',
  Accepted: 'Прийнято',
  Preparing: 'Готується',
  Delivering: 'В дорозі',
  Delivered: 'Виконано',
  Cancelled: 'Скасовано'
}

export const deliveryLabels: Record<DeliveryType, string> = {
  Standard: 'Стандартна',
  Express: 'Експрес',
  Pickup: 'Самовивіз'
}

export const paymentLabels: Record<PaymentType, string> = {
  Online: 'Онлайн карткою',
  Cash: 'Готівкою при отриманні'
}

export const paymentStatusLabels: Record<string, string> = {
  Pending: 'Очікує оплати',
  Paid: 'Оплачено',
  Failed: 'Помилка оплати',
  Refunded: 'Кошти повернено',
  Cancelled: 'Скасовано'
}

export const cuisineLabels: Record<string, string> = {
  Ukrainian: 'Українська',
  Italian: 'Італійська',
  Japanese: 'Японська',
  Georgian: 'Грузинська',
  American: 'Американська',
  Asian: 'Азійська',
  Other: 'Інша'
}

export const cuisineEmoji: Record<string, string> = {
  Ukrainian: '🥟',
  Italian: '🍕',
  Japanese: '🍣',
  Georgian: '🫓',
  American: '🍔',
  Asian: '🍜',
  Other: '🍽️'
}

export const cardLabels: Record<string, string> = {
  Standard: 'Стандартна',
  Regular: 'Постійний клієнт',
  Premium: 'Преміум'
}

export const transactionLabels: Record<string, string> = {
  Accrual: 'Нараховано',
  Redemption: 'Списано',
  Return: 'Повернено'
}

export function plural(n: number, one: string, few: string, many: string) {
  const mod10 = n % 10
  const mod100 = n % 100
  if (mod10 === 1 && mod100 !== 11) return one
  if (mod10 >= 2 && mod10 <= 4 && (mod100 < 12 || mod100 > 14)) return few
  return many
}
