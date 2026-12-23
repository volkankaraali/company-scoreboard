import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import '@testing-library/jest-dom/vitest'
import App from './App.tsx'
import { setAccessToken } from './session.ts'

const moneyPattern = /(?:₺|\bTL\b|\d{1,3}(?:[.\s]\d{3})*(?:,\d{2})|\d+[.,]\d{2})/

function jsonResponse(body: unknown, status = 200): Response {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json' },
  })
}

afterEach(() => {
  cleanup()
  setAccessToken(null)
  vi.unstubAllGlobals()
  vi.restoreAllMocks()
  window.history.replaceState({}, '', '/')
})

describe('App', () => {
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

  it('App_WhenAvailableAndUnsigned_ShowsSignIn', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn(async (input: RequestInfo) => {
        const url = String(input)
        if (url.endsWith('/availability')) {
          return jsonResponse({ status: 'available' })
        }
        return jsonResponse({ error: 'unauthorized' }, 401)
      }),
    )

    render(<App />)

    expect(await screen.findByRole('button', { name: 'Giriş yap' })).toBeInTheDocument()
    expect(screen.queryByText('Karne için henüz veri yok.')).not.toBeInTheDocument()
  })

  it('App_WhenUnsignedUiEmptyQuery_ShowsSignIn', async () => {
    window.history.replaceState({}, '', '/?ui=empty')
    vi.stubGlobal(
      'fetch',
      vi.fn(async (input: RequestInfo) => {
        const url = String(input)
        if (url.endsWith('/availability')) {
          return jsonResponse({ status: 'available' })
        }
        return jsonResponse({ error: 'unauthorized' }, 401)
      }),
    )

    render(<App />)

    expect(await screen.findByRole('button', { name: 'Giriş yap' })).toBeInTheDocument()
    expect(screen.queryByText('Karne için henüz veri yok.')).not.toBeInTheDocument()
    expect(screen.queryByText('Boreas')).not.toBeInTheDocument()
  })

  it('App_WhenOrganizationCreated_ShowsEmptyScorecardWithoutAmounts', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn(async (input: RequestInfo, init?: RequestInit) => {
        const url = String(input)
        if (url.endsWith('/availability')) {
          return jsonResponse({ status: 'available' })
        }
        if (url.endsWith('/session/refresh')) {
          return jsonResponse({ error: 'unauthorized' }, 401)
        }
        if (url.endsWith('/organizations') && init?.method === 'POST') {
          return jsonResponse({
            accessToken: 'token',
            organizationName: 'Boreas',
            tenantId: '11111111-1111-1111-1111-111111111111',
          })
        }
        return jsonResponse({ error: 'notFound' }, 404)
      }),
    )

    render(<App />)
    fireEvent.click(await screen.findByRole('button', { name: 'Kurum oluştur' }))
    fireEvent.change(screen.getByLabelText('Kurum adı'), { target: { value: 'Boreas' } })
    fireEvent.change(screen.getByLabelText('Ad'), { target: { value: 'Ada' } })
    fireEvent.change(screen.getByLabelText('E-posta'), { target: { value: 'ada@example.com' } })
    fireEvent.change(screen.getByLabelText('Parola'), { target: { value: 'password1' } })
    fireEvent.click(screen.getByRole('button', { name: 'Kurumu oluştur' }))

    expect(await screen.findByText('Boreas')).toBeInTheDocument()
    expect(screen.getByText('Karne için henüz veri yok.')).toBeInTheDocument()
    expect(document.body.textContent ?? '').not.toMatch(moneyPattern)
  })

  it('App_WhenReloadSignedIn_ShowsEmptyScorecard', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn(async (input: RequestInfo) => {
        const url = String(input)
        if (url.endsWith('/availability')) {
          return jsonResponse({ status: 'available' })
        }
        if (url.endsWith('/session/refresh')) {
          return jsonResponse({
            accessToken: 'token',
            organizationName: 'Boreas',
            tenantId: '11111111-1111-1111-1111-111111111111',
          })
        }
        return jsonResponse({ error: 'notFound' }, 404)
      }),
    )

    render(<App />)

    expect(await screen.findByText('Karne için henüz veri yok.')).toBeInTheDocument()
    expect(screen.getByRole('heading', { name: 'Şirket Karnesi' })).toBeInTheDocument()
  })

  it('App_WhenSignedOut_ShowsSignIn', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn(async (input: RequestInfo) => {
        const url = String(input)
        if (url.endsWith('/availability')) {
          return jsonResponse({ status: 'available' })
        }
        if (url.endsWith('/session/refresh')) {
          return jsonResponse({
            accessToken: 'token',
            organizationName: 'Boreas',
            tenantId: '11111111-1111-1111-1111-111111111111',
          })
        }
        if (url.endsWith('/session/sign-out')) {
          return new Response(null, { status: 204 })
        }
        return jsonResponse({ error: 'notFound' }, 404)
      }),
    )

    render(<App />)
    fireEvent.click(await screen.findByRole('button', { name: 'Çıkış' }))
    expect(await screen.findByRole('button', { name: 'Giriş yap' })).toBeInTheDocument()
    expect(screen.queryByText('Karne için henüz veri yok.')).not.toBeInTheDocument()
  })

  it('App_WhenSignInFails_ShowsGenericError', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn(async (input: RequestInfo) => {
        const url = String(input)
        if (url.endsWith('/availability')) {
          return jsonResponse({ status: 'available' })
        }
        if (url.endsWith('/session/refresh')) {
          return jsonResponse({ error: 'unauthorized' }, 401)
        }
        return jsonResponse({ error: 'signInFailed' }, 401)
      }),
    )

    render(<App />)
    fireEvent.click(await screen.findByRole('button', { name: 'Giriş yap' }))
    expect(await screen.findByText('Giriş bilgileri hatalı.')).toBeInTheDocument()
    expect(screen.queryByText('E-posta hatalı.')).not.toBeInTheDocument()
    expect(screen.queryByText('Parola hatalı.')).not.toBeInTheDocument()
  })

  it('App_WhenSignInEmailIsNotAnEmail_ShowsGenericError', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn(async (input: RequestInfo) => {
        const url = String(input)
        if (url.endsWith('/availability')) {
          return jsonResponse({ status: 'available' })
        }
        if (url.endsWith('/session/refresh')) {
          return jsonResponse({ error: 'unauthorized' }, 401)
        }
        return jsonResponse({ error: 'signInFailed' }, 401)
      }),
    )

    render(<App />)
    fireEvent.change(await screen.findByLabelText('E-posta'), { target: { value: 'not-an-email' } })
    fireEvent.change(screen.getByLabelText('Parola'), { target: { value: 'password1' } })
    fireEvent.click(screen.getByRole('button', { name: 'Giriş yap' }))
    expect(await screen.findByText('Giriş bilgileri hatalı.')).toBeInTheDocument()
    expect(screen.queryByText('E-posta hatalı.')).not.toBeInTheDocument()
  })

  it('App_WhenCreationInvalid_ShowsCheckDetails', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn(async (input: RequestInfo, init?: RequestInit) => {
        const url = String(input)
        if (url.endsWith('/availability')) {
          return jsonResponse({ status: 'available' })
        }
        if (url.endsWith('/session/refresh')) {
          return jsonResponse({ error: 'unauthorized' }, 401)
        }
        if (url.endsWith('/organizations') && init?.method === 'POST') {
          return jsonResponse({ error: 'invalid' }, 400)
        }
        return jsonResponse({ error: 'notFound' }, 404)
      }),
    )

    render(<App />)
    fireEvent.click(await screen.findByRole('button', { name: 'Kurum oluştur' }))
    fireEvent.click(screen.getByRole('button', { name: 'Kurumu oluştur' }))
    expect(await screen.findByText('Bilgileri kontrol edin.')).toBeInTheDocument()
  })

  it('App_WhenCreationEmailIsNotAnEmail_ShowsCheckDetails', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn(async (input: RequestInfo, init?: RequestInit) => {
        const url = String(input)
        if (url.endsWith('/availability')) {
          return jsonResponse({ status: 'available' })
        }
        if (url.endsWith('/session/refresh')) {
          return jsonResponse({ error: 'unauthorized' }, 401)
        }
        if (url.endsWith('/organizations') && init?.method === 'POST') {
          return jsonResponse({ error: 'invalid' }, 400)
        }
        return jsonResponse({ error: 'notFound' }, 404)
      }),
    )

    render(<App />)
    fireEvent.click(await screen.findByRole('button', { name: 'Kurum oluştur' }))
    fireEvent.change(screen.getByLabelText('Kurum adı'), { target: { value: 'Boreas' } })
    fireEvent.change(screen.getByLabelText('Ad'), { target: { value: 'Ada' } })
    fireEvent.change(screen.getByLabelText('E-posta'), { target: { value: 'not-an-email' } })
    fireEvent.change(screen.getByLabelText('Parola'), { target: { value: 'password1' } })
    fireEvent.click(screen.getByRole('button', { name: 'Kurumu oluştur' }))
    expect(await screen.findByText('Bilgileri kontrol edin.')).toBeInTheDocument()
  })
})
