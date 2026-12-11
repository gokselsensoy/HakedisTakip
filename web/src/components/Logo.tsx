import { useId } from 'react'

/**
 * Hakediş Takip logosu: altın bir madalyon içinde yükselen kolonlar (yapılan imalat),
 * arkasında üç kanat çizgisi (dönem dönem ilerleme).
 */
export function Logo({ boyut = 36, isim = true, koyuZemin = false }: { boyut?: number; isim?: boolean; koyuZemin?: boolean }) {
  const id = useId()
  const kanat = koyuZemin ? '#e6d08e' : '#a88932'
  return (
    <span style={{ display: 'inline-flex', alignItems: 'center', gap: 10 }}>
      <svg width={boyut} height={boyut} viewBox="0 0 48 48" role="img" aria-label="Hakediş Takip" style={{ flex: 'none' }}>
        <defs>
          <linearGradient id={`${id}-p`} x1="0" y1="0" x2="1" y2="1">
            <stop offset="0" stopColor="#e6d08e" />
            <stop offset="0.45" stopColor="#c9a84c" />
            <stop offset="1" stopColor="#a88932" />
          </linearGradient>
          <linearGradient id={`${id}-k`} x1="1" y1="0" x2="0" y2="0">
            <stop offset="0" stopColor={kanat} />
            <stop offset="1" stopColor={kanat} stopOpacity="0.25" />
          </linearGradient>
        </defs>
        <path fill={`url(#${id}-k)`} d="M21 19.5C15.5 13.5 9 11.8 3 13.2c5 2 10 4.4 15.2 8.6z" />
        <path fill={`url(#${id}-k)`} opacity="0.85" d="M19.6 24.2C13.8 20.8 8 20.3 2.5 21.9c5 1.2 10.2 2.8 16 5.2z" />
        <path fill={`url(#${id}-k)`} opacity="0.7" d="M19.8 28.6C14.8 27.4 9.6 28 5.2 30.4c4.6.2 9.6.1 15.1-.4z" />
        <circle cx="30" cy="25" r="13" fill={`url(#${id}-p)`} />
        <circle cx="30" cy="25" r="9.6" fill="none" stroke="#1a1a18" strokeOpacity="0.28" strokeWidth="1.2" />
        <g fill="#1a1a18">
          <rect x="24.6" y="25.5" width="2.6" height="5.5" rx="0.6" />
          <rect x="28.7" y="22" width="2.6" height="9" rx="0.6" />
          <rect x="32.8" y="18.5" width="2.6" height="12.5" rx="0.6" />
        </g>
      </svg>
      {isim && (
        <span
          className="hk-logo-name"
          style={{
            fontFamily: 'var(--mantine-font-family-headings)',
            fontWeight: 800,
            fontSize: 19,
            letterSpacing: '-0.02em',
            color: koyuZemin ? 'var(--hk-cream)' : 'var(--hk-ink)',
            whiteSpace: 'nowrap',
          }}
        >
          Hakediş<span style={{ color: koyuZemin ? 'var(--hk-gold-200)' : 'var(--hk-gold-600)' }}>Takip</span>
        </span>
      )}
    </span>
  )
}
