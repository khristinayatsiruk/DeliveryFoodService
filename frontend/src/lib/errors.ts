import { ApiError } from '../api/client'

const exact: Record<string, string> = {
  'A user with this email already exists.': 'Користувач з таким email уже існує.',
  'Address not found.': 'Адресу не знайдено.',
  'Authentication is required.': 'Потрібно увійти в акаунт.',
  'Cart contains dishes from another restaurant. Clear the cart or confirm replacement.': 'У кошику страви з іншого закладу.',
  'Cart is empty.': 'Кошик порожній.',
  'Cart item not found.': 'Позицію в кошику не знайдено.',
  'Current password is incorrect.': 'Поточний пароль невірний.',
  'Delivery address is required.': 'Оберіть адресу доставки.',
  'Dish not found.': 'Страву не знайдено.',
  'Invalid email or password.': 'Невірний email або пароль.',
  'Notification not found.': 'Сповіщення не знайдено.',
  'Only delivered orders can be reviewed.': 'Відгук можна залишити лише після виконання замовлення.',
  'Order not found.': 'Замовлення не знайдено.',
  'Restaurant is not accepting orders.': 'Заклад зараз не приймає замовлень.',
  'Restaurant not found.': 'Заклад не знайдено.',
  'This dish is not available right now.': 'Цієї страви зараз немає в наявності.',
  'This order has already been reviewed.': 'Ви вже залишили відгук на це замовлення.',
  'User not found.': 'Користувача не знайдено.'
}

const patterns: [RegExp, (m: RegExpMatchArray) => string][] = [
  [/^Address is outside the delivery zone \(([\d.]+) km, maximum ([\d.]+) km\)\.$/, m => `Адреса поза зоною доставки: ${m[1]} км, максимум ${m[2]} км. Оберіть самовивіз або іншу адресу.`],
  [/^Minimum order amount is ([\d.]+) UAH, current subtotal is ([\d.]+) UAH\.$/, m => `Мінімальне замовлення — ${m[1]} ₴, зараз у кошику на ${m[2]} ₴.`],
  [/^Restaurant is closed now\. Working hours: (.+)\.$/, m => `Заклад зараз зачинений. Години роботи: ${m[1]}.`],
  [/^Some dishes are no longer available: (.+)\.$/, m => `Деяких страв уже немає в наявності: ${m[1]}.`],
  [/^Order in status '(\w+)' cannot be .+\.$/, () => 'Цю дію вже не можна виконати для замовлення в поточному статусі.'],
  [/^Payment was declined: (.+)$/, m => `Оплату відхилено банком: ${m[1]}`],
  [/^Refund failed: (.+)$/, m => `Не вдалося повернути кошти: ${m[1]}`]
]

export function translate(message: string) {
  if (exact[message]) return exact[message]
  for (const [pattern, format] of patterns) {
    const match = message.match(pattern)
    if (match) return format(match)
  }
  return message
}

export const errorMessage = (e: unknown, fallback = 'Щось пішло не так.') =>
  e instanceof ApiError ? translate(e.message) : fallback
