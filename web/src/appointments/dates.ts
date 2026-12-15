const zone = 'America/Sao_Paulo'
const isoDay = new Intl.DateTimeFormat('en-CA', { timeZone: zone, year: 'numeric', month: '2-digit', day: '2-digit' })
const clock = new Intl.DateTimeFormat('pt-BR', { timeZone: zone, hour: '2-digit', minute: '2-digit' })
const longDay = new Intl.DateTimeFormat('pt-BR', { timeZone: 'UTC', weekday: 'long', day: '2-digit', month: '2-digit' })
const shortDay = new Intl.DateTimeFormat('pt-BR', { timeZone: 'UTC', day: '2-digit', month: '2-digit' })

const asDate = (day: string) => new Date(`${day}T00:00:00Z`)

export function shopDay(instant: Date | string): string {
  return isoDay.format(new Date(instant))
}

export function shopTime(instant: string): string {
  return clock.format(new Date(instant))
}

export function addDays(day: string, amount: number): string {
  const date = asDate(day)
  date.setUTCDate(date.getUTCDate() + amount)
  return date.toISOString().slice(0, 10)
}

export function isSunday(day: string): boolean {
  return asDate(day).getUTCDay() === 0
}

export function formatDay(day: string): string {
  const text = longDay.format(asDate(day))
  return text.charAt(0).toUpperCase() + text.slice(1)
}

export function formatShortDay(day: string): string {
  return shortDay.format(asDate(day))
}

export function slotLabel(time: string): string {
  return time.slice(0, 5)
}
