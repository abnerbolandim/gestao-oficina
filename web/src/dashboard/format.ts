const dayMonth = new Intl.DateTimeFormat('pt-BR', { day: '2-digit', month: '2-digit', timeZone: 'UTC' })

export function formatWeek(weekStart: string): string {
  return dayMonth.format(new Date(`${weekStart}T00:00:00Z`))
}

export function plural(count: number, one: string, many: string): string {
  return `${count} ${count === 1 ? one : many}`
}
