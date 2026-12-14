export function toDateTimeLocalValue(date: Date): string {
  const pad = (n: number) => String(n).padStart(2, '0')
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}T${pad(date.getHours())}:${pad(date.getMinutes())}`
}

export function defaultRentalWindow(): { startLocal: string; endLocal: string } {
  const start = new Date()
  start.setDate(start.getDate() + 1)
  start.setHours(10, 0, 0, 0)

  const end = new Date(start)
  end.setDate(end.getDate() + 3)

  return {
    startLocal: toDateTimeLocalValue(start),
    endLocal: toDateTimeLocalValue(end),
  }
}

export function localInputToIsoUtc(value: string): string | undefined {
  if (!value) return undefined
  const parsed = new Date(value)
  if (Number.isNaN(parsed.getTime())) return undefined
  return parsed.toISOString()
}

export function calculateRentalDays(startLocal: string, endLocal: string): number {
  const start = new Date(startLocal).getTime()
  const end = new Date(endLocal).getTime()
  if (Number.isNaN(start) || Number.isNaN(end) || end <= start) return 0
  return Math.max(1, Math.ceil((end - start) / (24 * 60 * 60 * 1000)))
}

export function formatRon(amount: number): string {
  return `${Math.round(amount * 100) / 100} RON`
}

export function parseFeatureIdList(raw: string | null): number[] {
  if (!raw) return []
  const seen = new Set<number>()
  const result: number[] = []
  for (const token of raw.split(',')) {
    const parsed = Number(token.trim())
    if (Number.isInteger(parsed) && parsed > 0 && !seen.has(parsed)) {
      seen.add(parsed)
      result.push(parsed)
    }
  }
  return result
}

export function carryDateQuery(startDate: string, endDate: string): string {
  const params = new URLSearchParams()
  if (startDate && endDate && startDate < endDate) {
    params.set('startDate', startDate)
    params.set('endDate', endDate)
  }
  const s = params.toString()
  return s ? `?${s}` : ''
}
