import type { ReactNode } from 'react'

const tones = {
  error: 'notice notice--bad',
  warn: 'notice notice--wait',
  info: 'notice',
  success: 'notice',
} as const

export function Alert({ tone = 'error', children }: { tone?: keyof typeof tones; children: ReactNode }) {
  return (
    <div role={tone === 'error' ? 'alert' : 'status'} className={tones[tone]}>
      {children}
    </div>
  )
}
