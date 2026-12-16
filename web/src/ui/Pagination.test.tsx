import { render, screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { Pagination } from './Pagination'

describe('Pagination', () => {
  it('hides the buttons when everything fits in one page', () => {
    render(<Pagination page={1} pageSize={20} total={12} onChange={() => {}} />)

    expect(screen.getByText('1–12 de 12')).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Próxima' })).not.toBeInTheDocument()
  })

  it('shows the buttons when there is more than one page', () => {
    render(<Pagination page={1} pageSize={20} total={45} onChange={() => {}} />)

    expect(screen.getByRole('button', { name: 'Anterior' })).toBeDisabled()
    expect(screen.getByRole('button', { name: 'Próxima' })).toBeEnabled()
  })
})
