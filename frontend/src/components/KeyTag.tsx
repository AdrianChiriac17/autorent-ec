import type { CSSProperties } from 'react'

type Props = {
  label: string
  size?: 'sm' | 'md' | 'lg'
  out?: boolean
  holeColor?: string
  className?: string
  style?: CSSProperties
}

export function KeyTag({ label, size = 'md', out = false, holeColor, className = '', style }: Props) {
  const sizeClass = size === 'sm' ? 'tag--sm' : size === 'lg' ? 'tag--lg' : ''
  const outClass = out ? 'tag--out' : ''
  const mergedStyle: CSSProperties | undefined = holeColor ? ({ ...style, '--hole': holeColor } as CSSProperties) : style

  return (
    <span className={`tag ${sizeClass} ${outClass} ${className}`.trim()} style={mergedStyle}>
      {label}
    </span>
  )
}
