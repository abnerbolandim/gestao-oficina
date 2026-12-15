import { NavLink, Outlet } from 'react-router'
import { useAuth } from '../auth/context'
import { roleLabels } from '../auth/session'
import { Logo } from './Logo'
import { ServerWakeNotice } from './ServerWakeNotice'

const links = [
  { to: '/resumo', label: 'Resumo' },
  { to: '/agenda', label: 'Agenda' },
  { to: '/ordens', label: 'Ordens de serviço' },
  { to: '/clientes', label: 'Clientes' },
  { to: '/veiculos', label: 'Veículos' },
  { to: '/pecas', label: 'Peças' },
]

export function AppLayout() {
  const { session, logout } = useAuth()

  return (
    <div className="shell">
      <aside className="sidebar">
        <Logo />
        <nav aria-label="Menu principal">
          <ul>
            {links.map((link) => (
              <li key={link.to}>
                <NavLink to={link.to} className="nav-link">
                  {link.label}
                </NavLink>
              </li>
            ))}
          </ul>
        </nav>
        {session && (
          <div className="user">
            <div>
              <p className="user-name">{session.name}</p>
              <p className="user-role">{roleLabels[session.role]}</p>
            </div>
            <button type="button" className="button ghost small" onClick={logout}>
              Sair
            </button>
          </div>
        )}
      </aside>
      <main className="content">
        <Outlet />
      </main>
      <ServerWakeNotice />
    </div>
  )
}
