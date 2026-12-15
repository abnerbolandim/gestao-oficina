import { Navigate, type RouteObject } from 'react-router'
import { AgendaPage } from './appointments/AgendaPage'
import { LoginPage } from './auth/LoginPage'
import { RequireAuth } from './auth/RequireAuth'
import { CustomersPage } from './customers/CustomersPage'
import { DashboardPage } from './dashboard/DashboardPage'
import { AppLayout } from './layout/AppLayout'
import { OrderPage } from './orders/OrderPage'
import { OrdersPage } from './orders/OrdersPage'
import { PartsPage } from './parts/PartsPage'
import { VehiclePage } from './vehicles/VehiclePage'
import { VehiclesPage } from './vehicles/VehiclesPage'

export const routes: RouteObject[] = [
  { path: '/login', element: <LoginPage /> },
  {
    element: <RequireAuth />,
    children: [
      {
        element: <AppLayout />,
        children: [
          { index: true, element: <Navigate to="/resumo" replace /> },
          { path: 'resumo', element: <DashboardPage /> },
          { path: 'agenda', element: <AgendaPage /> },
          { path: 'ordens', element: <OrdersPage /> },
          { path: 'ordens/:id', element: <OrderPage /> },
          { path: 'clientes', element: <CustomersPage /> },
          { path: 'veiculos', element: <VehiclesPage /> },
          { path: 'veiculos/:id', element: <VehiclePage /> },
          { path: 'pecas', element: <PartsPage /> },
        ],
      },
    ],
  },
  { path: '*', element: <Navigate to="/" replace /> },
]
