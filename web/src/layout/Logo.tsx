export function Logo() {
  return (
    <div className="logo">
      <svg viewBox="0 0 32 32" width="32" height="32" aria-hidden="true">
        <rect width="32" height="32" rx="7" fill="currentColor" />
        <path
          fill="none"
          stroke="var(--accent)"
          strokeWidth="3"
          strokeLinecap="round"
          strokeLinejoin="round"
          d="M19.5 8.5a5 5 0 0 0-6.2 6.2L8 20a2.1 2.1 0 0 0 3 3l5.3-5.3a5 5 0 0 0 6.2-6.2l-3 3-2.6-.4-.4-2.6z"
        />
      </svg>
      <span>
        Oficina <strong>Modelo</strong>
      </span>
    </div>
  )
}
