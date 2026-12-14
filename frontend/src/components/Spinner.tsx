export function Spinner({ label = 'Loading' }: { label?: string }) {
  return (
    <div role="status" className="wrap flex items-center justify-center gap-3 py-16 muted">
      <span className="size-5 animate-spin rounded-full border-2 border-rule border-t-ink" aria-hidden />
      <span>{label}…</span>
    </div>
  )
}
