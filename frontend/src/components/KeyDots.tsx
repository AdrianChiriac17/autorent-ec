type Props = {
  filled: number
  total: number
}

export function KeyDots({ filled, total }: Props) {
  const safeTotal = Math.max(0, total)
  const safeFilled = Math.max(0, Math.min(filled, safeTotal))

  return (
    <span className="keys" aria-hidden="true">
      {Array.from({ length: safeTotal }, (_, index) => (
        <i key={index} className={index < safeFilled ? undefined : 'out'} />
      ))}
    </span>
  )
}
