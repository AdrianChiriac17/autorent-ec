import type { ButtonHTMLAttributes } from 'react'

const variants = {
  primary: 'btn btn--primary',
  accent: 'btn btn--primary',
  secondary: 'btn',
  ghost: 'btn btn--quiet',
  quiet: 'btn btn--quiet',
} as const

type Props = ButtonHTMLAttributes<HTMLButtonElement> & {
  variant?: keyof typeof variants
  block?: boolean
  busy?: boolean
}

export function Button({
  variant = 'primary',
  block = false,
  busy = false,
  disabled,
  className = '',
  children,
  ...rest
}: Props) {
  return (
    <button
      {...rest}
      disabled={disabled || busy}
      aria-busy={busy || undefined}
      className={`${variants[variant]} ${block ? 'btn--block' : ''} ${className}`.trim()}
    >
      {busy && <span className="size-4 animate-spin rounded-full border-2 border-current border-t-transparent" aria-hidden />}
      {children}
    </button>
  )
}
