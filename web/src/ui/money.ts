const money = new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' })
const date = new Intl.DateTimeFormat('pt-BR', { dateStyle: 'short' })
const dateTime = new Intl.DateTimeFormat('pt-BR', { dateStyle: 'short', timeStyle: 'short' })

export function formatMoney(value: number): string {
  return money.format(value).replace(/\u00a0/g, ' ')
}

export function formatDateTime(value: string): string {
  return dateTime.format(new Date(value))
}

export function formatDate(value: string): string {
  return date.format(new Date(value))
}
