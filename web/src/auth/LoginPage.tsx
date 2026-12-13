import { useState, type FormEvent } from 'react'
import { Navigate, useLocation, useNavigate } from 'react-router'
import { ApiError } from '../api/client'
import { Logo } from '../layout/Logo'
import { useAuth } from './context'

const demoAccounts = [
  { email: 'atendente@oficina.dev', label: 'Atendente', hint: 'cadastra clientes e abre OS' },
  { email: 'mecanico@oficina.dev', label: 'Mecânico', hint: 'lança serviços e conclui OS' },
]

const demoPassword = 'Oficina@123'

export function LoginPage() {
  const { session, login } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [pending, setPending] = useState(false)

  const from = (location.state as { from?: string } | null)?.from ?? '/clientes'

  if (session) return <Navigate to={from} replace />

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setError(null)
    setPending(true)
    try {
      await login(email.trim(), password)
      navigate(from, { replace: true })
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Não foi possível entrar.')
      setPending(false)
    }
  }

  function fillDemo(account: string) {
    setEmail(account)
    setPassword(demoPassword)
    setError(null)
  }

  return (
    <main className="login">
      <section className="login-card" aria-labelledby="login-title">
        <Logo />
        <h1 id="login-title">Entrar no painel</h1>
        <p className="muted">Use sua conta da oficina para continuar.</p>

        <form onSubmit={handleSubmit} className="stack">
          <label className="field">
            <span>E-mail</span>
            <input
              type="email"
              name="email"
              autoComplete="username"
              required
              value={email}
              onChange={(e) => setEmail(e.target.value)}
            />
          </label>
          <label className="field">
            <span>Senha</span>
            <input
              type="password"
              name="password"
              autoComplete="current-password"
              required
              value={password}
              onChange={(e) => setPassword(e.target.value)}
            />
          </label>

          {error && (
            <p role="alert" className="form-error">
              {error}
            </p>
          )}

          <button type="submit" className="button primary" disabled={pending}>
            {pending ? 'Entrando…' : 'Entrar'}
          </button>
        </form>

        <div className="demo">
          <p className="demo-title">Contas de demonstração</p>
          <ul>
            {demoAccounts.map((account) => (
              <li key={account.email}>
                <button type="button" className="demo-account" onClick={() => fillDemo(account.email)}>
                  <strong>{account.label}</strong>
                  <span>{account.hint}</span>
                </button>
              </li>
            ))}
          </ul>
        </div>
      </section>
    </main>
  )
}
