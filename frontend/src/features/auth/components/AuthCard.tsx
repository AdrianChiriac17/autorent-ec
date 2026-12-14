import type { ReactNode } from 'react'

/** Shared slip frame for the login and register screens. */
export function AuthCard({
  title,
  subtitle,
  children,
  footer,
}: {
  title: string
  subtitle: string
  children: ReactNode
  footer: ReactNode
}) {
  return (
    <div className="page">
      <div className="wrap">
        <div className="auth slip slip--pad">
          <h1>{title}</h1>
          <p className="muted">{subtitle}</p>
          <div style={{ marginTop: 18 }}>{children}</div>
          <p style={{ margin: '16px 0 0' }}>{footer}</p>
        </div>
      </div>
    </div>
  )
}
