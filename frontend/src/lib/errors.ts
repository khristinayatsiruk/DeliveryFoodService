import { ApiError } from '../api/client'

const exact: Record<string, string> = {
  'Active delivery not found.': 'Активну доставку не знайдено.',
  'Amount must not be zero.': 'Кількість бонусів не може бути нульовою.',
  'Bonus balance cannot become negative.': 'Не можна списати більше бонусів, ніж є на рахунку.',
  'Category contains dishes. Move or delete them first.': 'У категорії є страви. Спершу перенесіть або видаліть їх.',
  'Category not found.': 'Категорію не знайдено.',
  'Courier availability cannot be changed during a delivery.': 'Не можна змінити зміну кур’єра під час доставки.',
  'Courier is busy with another delivery.': 'Кур’єр зараз везе інше замовлення.',
  'Courier not found.': 'Кур’єра не знайдено.',
  'Dish is used in orders. Mark it as unavailable instead.': 'Страва є в замовленнях — позначте її як відсутню замість видалення.',
  'Loyalty program is available only for customers.': 'Програма лояльності доступна лише клієнтам.',
  'No couriers are available right now.': 'Зараз немає вільних кур’єрів.',
  'Only pickup orders can be completed without delivery.': 'Без доставки можна завершити лише замовлення на самовивіз.',
  'Pickup is always free and has no tariff to change.': 'Самовивіз завжди безкоштовний.',
  'Pickup orders are not delivered by a courier.': 'Замовлення на самовивіз не передаються кур’єру.',
  'Report not found.': 'Звіт не знайдено.',
  'The end of the period must not be earlier than its start.': 'Кінець періоду не може бути раніше за початок.',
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
  [/^The period must not exceed (\d+) days\.$/, m => `Період не може бути довшим за ${m[1]} днів.`],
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
