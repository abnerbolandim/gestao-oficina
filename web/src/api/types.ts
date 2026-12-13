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
