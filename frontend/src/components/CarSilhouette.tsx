export type CarBodyShape = 'hatch' | 'suv' | 'estate'

export function CarSilhouette({ shape, color }: { shape: CarBodyShape; color?: string }) {
  return (
    <svg viewBox="0 0 240 100" aria-hidden="true" style={color ? { color } : undefined}>
      {shape === 'hatch' && (
        <>
          <path
            fill="currentColor"
            d="M10 74c0-13 4-20 18-24l32-7c16-17 34-23 58-23h34c20 0 34 8 50 25l16 5c9 3 12 9 12 24v4H10z"
          />
          <path
            fill="#fff"
            opacity=".85"
            d="M70 44c12-12 26-17 44-17v17zm52-17h30c14 0 24 6 34 17h-64z"
          />
          <circle cx="62" cy="78" r="17" fill="#17202b" />
          <circle cx="62" cy="78" r="7" fill="#cbd2ce" />
          <circle cx="184" cy="78" r="17" fill="#17202b" />
          <circle cx="184" cy="78" r="7" fill="#cbd2ce" />
        </>
      )}
      {shape === 'suv' && (
        <>
          <path
            fill="currentColor"
            d="M8 76V54c0-8 4-12 14-14l34-5c14-17 30-23 54-23h58c18 0 30 8 42 24l14 4c7 2 8 8 8 16v20z"
          />
          <path
            fill="#fff"
            opacity=".85"
            d="M66 36c11-12 24-17 42-17v17zm50-17h50c12 0 22 6 30 17h-80z"
          />
          <circle cx="60" cy="78" r="19" fill="#17202b" />
          <circle cx="60" cy="78" r="8" fill="#cbd2ce" />
          <circle cx="186" cy="78" r="19" fill="#17202b" />
          <circle cx="186" cy="78" r="8" fill="#cbd2ce" />
        </>
      )}
      {shape === 'estate' && (
        <>
          <path
            fill="currentColor"
            d="M8 74c0-13 4-20 18-24l30-7c16-17 34-23 58-23h84c12 0 18 6 22 20l6 10c5 3 6 8 6 20v8H8z"
          />
          <path
            fill="#fff"
            opacity=".85"
            d="M66 44c12-12 26-17 44-17v17zm52-17h44v17h-44zm52 0h26c8 0 12 5 15 17h-41z"
          />
          <circle cx="60" cy="78" r="17" fill="#17202b" />
          <circle cx="60" cy="78" r="7" fill="#cbd2ce" />
          <circle cx="186" cy="78" r="17" fill="#17202b" />
          <circle cx="186" cy="78" r="7" fill="#cbd2ce" />
        </>
      )}
    </svg>
  )
}
