import { cleanup, render, screen, waitFor } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import '@testing-library/jest-dom/vitest'
import App from './App.tsx'

const moneyPattern = /(?:₺|\bTL\b|\d{1,3}(?:[.\s]\d{3})*(?:,\d{2})|\d+[.,]\d{2})/

function jsonResponse(body: unknown, status = 200): Response {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json' },
  })
}

afterEach(() => {
  cleanup()
  vi.unstubAllGlobals()
  vi.restoreAllMocks()
})

describe('App', () => {
  it('App_WhenServiceAvailable_ShowsEmptyScorecardWithoutAmounts', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn().mockResolvedValue(jsonResponse({ status: 'available' })),
    )

    render(<App />)

    const heading = await screen.findByRole('heading', { name: 'Şirket Karnesi' })
    expect(heading).toBeInTheDocument()
    expect(await screen.findByText('Karne için henüz veri yok.')).toBeInTheDocument()
    expect(screen.queryByText(moneyPattern)).not.toBeInTheDocument()
    expect(document.body.textContent ?? '').not.toMatch(moneyPattern)

    const shell = screen.getByRole('main')
    shell.focus()
    expect(shell).toHaveFocus()
  })

  it('App_WhenAvailabilityUnknown_ShowsLoading', () => {
    vi.stubGlobal(
      'fetch',
      vi.fn().mockReturnValue(new Promise(() => undefined)),
    )

    render(<App />)

    expect(screen.getByText('Yükleniyor…')).toBeInTheDocument()
    expect(screen.queryByText('Karne için henüz veri yok.')).not.toBeInTheDocument()
  })

  it('App_WhenServiceUnreachable_ShowsErrorWithoutInternalDetail', async () => {
    vi.stubGlobal('fetch', vi.fn().mockRejectedValue(new Error('connect ECONNREFUSED 127.0.0.1:5013')))

    render(<App />)

    await waitFor(() => {
      expect(screen.getByText('Hizmete şu an ulaşılamıyor.')).toBeInTheDocument()
    })

    const text = document.body.textContent ?? ''
    expect(text).not.toMatch(/ECONNREFUSED|127\.0\.0\.1|5013|stack|Exception|Npgsql/i)
  })
})
