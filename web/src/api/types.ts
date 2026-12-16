export type Role = 'atendente' | 'mecanico'

export type LoginResponse = {
  token: string
  expiresAt: string
  name: string
  role: Role
}

export type Paged<T> = {
  items: T[]
  page: number
  pageSize: number
  total: number
}

export type Customer = {
  id: string
  name: string
  cpf: string
  phone: string
  email: string | null
  createdAt: string
}

export type CustomerInput = {
  name: string
  cpf: string
  phone: string
  email: string | null
}

export type Vehicle = {
  id: string
  customerId: string
  customerName: string
  plate: string
  brand: string
  model: string
  year: number
  createdAt: string
}

export type VehicleInput = {
  customerId: string
  plate: string
  brand: string
  model: string
  year: number
}

export type ServiceOrderStatus = 'Open' | 'InProgress' | 'Done' | 'Cancelled'

export type ServiceOrderSummary = {
  id: string
  number: number
  status: ServiceOrderStatus
  plate: string
  customerName: string
  total: number
  createdAt: string
}

export type ServiceItem = {
  id: string
  description: string
  price: number
}

export type PartItem = {
  id: string
  partId: string
  partName: string
  quantity: number
  unitPrice: number
  subtotal: number
}

export type ServiceOrder = {
  id: string
  number: number
  vehicleId: string
  complaint: string
  status: ServiceOrderStatus
  services: ServiceItem[]
  parts: PartItem[]
  total: number
  createdAt: string
  startedAt: string | null
  finishedAt: string | null
}

export type AuditEntry = {
  at: string
  userName: string
  description: string
}

export type VehicleHistory = {
  vehicle: Vehicle
  visits: number
  totalSpent: number
  lastVisit: string | null
  orders: ServiceOrder[]
}

export type AppointmentStatus = 'Scheduled' | 'Arrived' | 'Cancelled'

export type Appointment = {
  id: string
  startsAt: string
  reason: string
  status: AppointmentStatus
  serviceOrderId: string | null
  vehicleId: string
  plate: string
  brand: string
  model: string
  customerName: string
  customerPhone: string
}

export type Slot = {
  time: string
  booked: number
  available: boolean
}

export type Part = {
  id: string
  name: string
  sku: string
  price: number
  stock: number
}

export type PartInput = {
  name: string
  sku: string
  price: number
  stock: number
}

export type WeeklyRevenue = {
  weekStart: string
  revenue: number
  orders: number
}

export type Dashboard = {
  revenueThisMonth: number
  revenueLastMonth: number
  doneThisMonth: number
  averageTicket: number
  open: number
  inProgress: number
  weeks: WeeklyRevenue[]
  lowStock: Part[]
  waiting: ServiceOrderSummary[]
}
