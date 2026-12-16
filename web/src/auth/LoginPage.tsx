import { useEffect, useState, type FormEvent } from 'react'
import { Navigate, useLocation, useNavigate } from 'react-router'
import { ApiError, isServerAsleep, wakeServer } from '../api/client'
import { Logo } from '../layout/Logo'
import { PageTitle } from '../layout/PageTitle'
import { useFormErrors } from '../ui/useFormErrors'
import { useAuth } from './context'

const demoAccounts = [
  { email: 'atendente@oficina.dev', label: 'Atendente', hint: 'cadastra clientes e abre OS' },
  { email: 'mecanico@oficina.dev', label: 'Mecânico', hint: 'lança serviços e conclui OS' },
]

const demoPassword = 'Oficina@123'

const slowAfterMs = 3_000
const retryEveryMs = 3_000
const giveUpAfterMs = 90_000

const wait = (ms: number) => new Promise((resolve) => setTimeout(resolve, ms))

export function LoginPage() {
  const { session, login } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [pending, setPending] = useState(false)
  const [waking, setWaking] = useState(false)

  useEffect(() => {
    wakeServer()
  }, [])

  const check = useFormErrors(handleSubmit)

  const from = (location.state as { from?: string } | null)?.from ?? '/resumo'

  if (session) return <Navigate to={from} replace />

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setError(null)
    setPending(true)
    const startedAt = Date.now()
    const slow = setTimeout(() => setWaking(true), slowAfterMs)
    try {
      for (;;) {
        try {
          await login(email.trim(), password)
          break
        } catch (err) {
          if (!isServerAsleep(err) || Date.now() - startedAt > giveUpAfterMs) throw err
          setWaking(true)
          await wait(retryEveryMs)
        }
      }
      navigate(from, { replace: true })
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Não foi possível entrar.')
      setPending(false)
    } finally {
      clearTimeout(slow)
      setWaking(false)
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
        <PageTitle text="Entrar" />
        <Logo />
        <h1 id="login-title">Entrar no painel</h1>
        <p className="muted">Use sua conta da oficina para continuar.</p>

        <form {...check.form} className="stack">
          <label className="field">
            <span>E-mail</span>
            <input
              {...check.field('email')}
              type="email"
              autoComplete="username"
              required
              value={email}
              onChange={(e) => setEmail(e.target.value)}
            />
            {check.error('email')}
          </label>
          <label className="field">
            <span>Senha</span>
            <input
              {...check.field('password')}
              type="password"
              autoComplete="current-password"
              required
              value={password}
              onChange={(e) => setPassword(e.target.value)}
            />
            {check.error('password')}
          </label>

          {error && (
            <p role="alert" className="form-error">
              {error}
            </p>
          )}

          {waking && (
            <p role="status" className="form-note">
              Acordando o servidor… Esta demonstração roda num plano gratuito que desliga quando ninguém usa, então
              o primeiro acesso pode levar até 1 minuto.
            </p>
          )}

          <button type="submit" className="button primary" disabled={pending}>
            {pending ? (waking ? 'Acordando o servidor…' : 'Entrando…') : 'Entrar'}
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
