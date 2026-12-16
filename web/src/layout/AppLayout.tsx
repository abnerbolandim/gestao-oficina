import { useEffect, useRef } from 'react'
import { NavLink, Outlet, ScrollRestoration, useLocation } from 'react-router'
import { useAuth } from '../auth/context'
import { roleLabels } from '../auth/session'
import { LiveStatus } from '../live/LiveStatus'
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
  const { pathname } = useLocation()
  const menu = useRef<HTMLUListElement>(null)
  const content = useRef<HTMLElement>(null)
  const shownPath = useRef(pathname)

  function markHiddenItems() {
    const list = menu.current
    if (!list) return
    list.classList.toggle('more', list.scrollLeft + list.clientWidth < list.scrollWidth - 1)
    list.classList.toggle('past', list.scrollLeft > 1)
  }

  useEffect(() => {
    const list = menu.current
    const active = list?.querySelector('.active')
    if (list && active && list.scrollWidth > list.clientWidth) {
      const box = list.getBoundingClientRect()
      const item = active.getBoundingClientRect()
      list.scrollLeft += item.left - box.left - (box.width - item.width) / 2
    }
    markHiddenItems()
  }, [pathname])

  useEffect(() => {
    if (shownPath.current === pathname) return
    shownPath.current = pathname
    content.current?.focus({ preventScroll: true })
  }, [pathname])

  useEffect(() => {
    window.addEventListener('resize', markHiddenItems)
    return () => window.removeEventListener('resize', markHiddenItems)
  }, [])

  return (
    <div className="shell">
      <a href="#conteudo" className="skip-link">
        Pular para o conteúdo
      </a>
      <aside className="sidebar">
        <Logo />
        <nav aria-label="Menu principal">
          <ul ref={menu} onScroll={markHiddenItems}>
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
              <LiveStatus />
            </div>
            <button type="button" className="button ghost small" onClick={logout}>
              Sair
            </button>
          </div>
        )}
      </aside>
      <main id="conteudo" className="content" ref={content} tabIndex={-1}>
        <Outlet />
      </main>
      <ServerWakeNotice />
      <ScrollRestoration />
    </div>
  )
}
