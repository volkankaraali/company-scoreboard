import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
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
            role: 'Owner',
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
            role: 'Owner',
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
            role: 'Owner',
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

  it('App_WhenInviteUnknown_ShowsLoading', () => {
    window.history.replaceState({}, '', '/?davet=pending-token')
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
        return new Promise(() => undefined)
      }),
    )

    render(<App />)

    expect(screen.getByText('Yükleniyor…')).toBeInTheDocument()
    expect(screen.queryByText('Bu davet kullanılamıyor.')).not.toBeInTheDocument()
  })

  it('App_WhenOwnerCreatesInvite_ShowsCopyableLinkAndPendingRow', async () => {
    const writeText = vi.fn().mockResolvedValue(undefined)
    Object.defineProperty(navigator, 'clipboard', { value: { writeText }, configurable: true })
    vi.stubGlobal(
      'fetch',
      vi.fn(async (input: RequestInfo, init?: RequestInit) => {
        const url = String(input)
        if (url.endsWith('/availability')) {
          return jsonResponse({ status: 'available' })
        }
        if (url.endsWith('/session/refresh')) {
          return jsonResponse({
            accessToken: 'token',
            organizationName: 'Boreas',
            tenantId: '11111111-1111-1111-1111-111111111111',
            role: 'Owner',
          })
        }
        if (url.endsWith('/members')) {
          return jsonResponse({
            members: [
              { id: 'm1', name: 'Ada', email: 'ada@example.com', role: 'Owner' },
              { id: 'm2', name: 'Zeynep', email: 'zeynep@example.com', role: 'Owner' },
              { id: 'm3', name: 'Can', email: 'can@example.com', role: 'Sales' },
            ],
            pendingInvitations:
              init?.method === 'POST'
                ? []
                : [
                    { id: 'i1', email: 'deniz@example.com', role: 'Finance', token: 'invite-token' },
                    { id: 'i2', email: 'efe@example.com', role: 'Viewer', token: 'later-token' },
                  ],
          })
        }
        if (url.endsWith('/invitations') && init?.method === 'POST') {
          return jsonResponse({ id: 'i1', email: 'can@example.com', role: 'Sales', token: 'invite-token' })
        }
        return jsonResponse({ error: 'notFound' }, 404)
      }),
    )

    render(<App />)
    fireEvent.click(await screen.findByRole('button', { name: 'Üyeler' }))
    expect(await screen.findByRole('heading', { name: 'Üyeler' })).toBeInTheDocument()
    const inviteForm = screen.getByRole('button', { name: 'Davet oluştur' }).closest('form')
    expect(inviteForm).not.toBeNull()
    fireEvent.change(within(inviteForm!).getByLabelText('E-posta'), { target: { value: 'can@example.com' } })
    fireEvent.change(within(inviteForm!).getByLabelText('Rol'), { target: { value: 'Sales' } })
    fireEvent.click(screen.getByRole('button', { name: 'Davet oluştur' }))

    expect(await screen.findByText(/davet=invite-token/)).toBeInTheDocument()
    expect(screen.getByText(/can@example.com/)).toBeInTheDocument()
    const memberItems = screen.getAllByRole('listitem').map((item) => item.textContent ?? '')
    expect(memberItems[0]).toContain('Ada')
    expect(memberItems[1]).toContain('Zeynep')
    expect(memberItems[2]).toContain('Can')
    expect(memberItems[3]).toContain('deniz@example.com')
    expect(memberItems[4]).toContain('efe@example.com')
    expect(screen.getAllByRole('button', { name: 'Bağlantıyı kopyala' }).length).toBeGreaterThan(0)
    fireEvent.click(screen.getAllByRole('button', { name: 'Bağlantıyı kopyala' })[0])
    expect(await screen.findByText('Bağlantı kopyalandı.')).toBeInTheDocument()
  })

  it('App_WhenInviteAccepted_ShowsEmptyScorecardForRole', async () => {
    window.history.replaceState({}, '', '/?davet=invite-token')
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
        if (url.includes('/invites/') && init?.method !== 'POST') {
          return jsonResponse({ organizationName: 'Boreas', email: 'can@example.com', role: 'Sales' })
        }
        if (url.includes('/invites/') && init?.method === 'POST') {
          return jsonResponse({
            accessToken: 'token',
            organizationName: 'Boreas',
            tenantId: '11111111-1111-1111-1111-111111111111',
            role: 'Sales',
          })
        }
        return jsonResponse({ error: 'notFound' }, 404)
      }),
    )

    render(<App />)
    expect(await screen.findByRole('heading', { name: 'Daveti kabul et' })).toBeInTheDocument()
    expect(screen.getByText('Boreas')).toBeInTheDocument()
    expect(screen.getByText('can@example.com')).toBeInTheDocument()
    expect(screen.getByText('Satış')).toBeInTheDocument()
    fireEvent.change(screen.getByLabelText('Ad'), { target: { value: 'Can' } })
    fireEvent.change(screen.getByLabelText('Parola'), { target: { value: 'password1' } })
    fireEvent.click(screen.getByRole('button', { name: 'Katıl' }))

    expect(await screen.findByText('Karne için henüz veri yok.')).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Üyeler' })).not.toBeInTheDocument()
    expect(document.body.textContent ?? '').not.toMatch(moneyPattern)
  })

  it('App_WhenNonOwnerSignedIn_HidesMembers', async () => {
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
            role: 'Viewer',
          })
        }
        return jsonResponse({ error: 'notFound' }, 404)
      }),
    )

    render(<App />)
    expect(await screen.findByText('Karne için henüz veri yok.')).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Üyeler' })).not.toBeInTheDocument()
  })

  it('App_WhenInviteInvalid_ShowsUnavailable', async () => {
    window.history.replaceState({}, '', '/?davet=bad-token')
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
        return jsonResponse({ error: 'inviteUnavailable' }, 404)
      }),
    )

    render(<App />)
    expect(await screen.findByText('Bu davet kullanılamıyor.')).toBeInTheDocument()
  })

  it('App_WhenInviteAcceptInvalid_ShowsCheckDetails', async () => {
    window.history.replaceState({}, '', '/?davet=invite-token')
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
        if (url.includes('/invites/') && init?.method !== 'POST') {
          return jsonResponse({ organizationName: 'Boreas', email: 'can@example.com', role: 'Sales' })
        }
        if (url.includes('/invites/') && init?.method === 'POST') {
          return jsonResponse({ error: 'invalid' }, 400)
        }
        return jsonResponse({ error: 'notFound' }, 404)
      }),
    )

    render(<App />)
    expect(await screen.findByRole('heading', { name: 'Daveti kabul et' })).toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: 'Katıl' }))
    expect(await screen.findByText('Bilgileri kontrol edin.')).toBeInTheDocument()
    expect(screen.queryByText('Karne için henüz veri yok.')).not.toBeInTheDocument()
  })

  it('App_WhenInvitePreviewRateLimited_ShowsRetryLater', async () => {
    window.history.replaceState({}, '', '/?davet=guess-token')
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
        return jsonResponse({ error: 'rateLimited' }, 429)
      }),
    )

    render(<App />)
    expect(await screen.findByText('Daha sonra yeniden deneyin.')).toBeInTheDocument()
    expect(screen.queryByText('Bu davet kullanılamıyor.')).not.toBeInTheDocument()
  })

  it('App_WhenInviteFormInvalid_ShowsCheckDetails', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn(async (input: RequestInfo, init?: RequestInit) => {
        const url = String(input)
        if (url.endsWith('/availability')) {
          return jsonResponse({ status: 'available' })
        }
        if (url.endsWith('/session/refresh')) {
          return jsonResponse({
            accessToken: 'token',
            organizationName: 'Boreas',
            tenantId: '11111111-1111-1111-1111-111111111111',
            role: 'Owner',
          })
        }
        if (url.endsWith('/members')) {
          return jsonResponse({
            members: [{ id: 'm1', name: 'Ada', email: 'ada@example.com', role: 'Owner' }],
            pendingInvitations: [],
          })
        }
        if (url.endsWith('/invitations') && init?.method === 'POST') {
          return jsonResponse({ error: 'invalid' }, 400)
        }
        return jsonResponse({ error: 'notFound' }, 404)
      }),
    )

    render(<App />)
    fireEvent.click(await screen.findByRole('button', { name: 'Üyeler' }))
    fireEvent.click(await screen.findByRole('button', { name: 'Davet oluştur' }))
    expect(await screen.findByText('Bilgileri kontrol edin.')).toBeInTheDocument()
  })

  it('App_WhenInviteEmailTaken_ShowsTakenCopy', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn(async (input: RequestInfo, init?: RequestInit) => {
        const url = String(input)
        if (url.endsWith('/availability')) {
          return jsonResponse({ status: 'available' })
        }
        if (url.endsWith('/session/refresh')) {
          return jsonResponse({
            accessToken: 'token',
            organizationName: 'Boreas',
            tenantId: '11111111-1111-1111-1111-111111111111',
            role: 'Owner',
          })
        }
        if (url.endsWith('/members')) {
          return jsonResponse({
            members: [{ id: 'm1', name: 'Ada', email: 'ada@example.com', role: 'Owner' }],
            pendingInvitations: [],
          })
        }
        if (url.endsWith('/invitations') && init?.method === 'POST') {
          return jsonResponse({ error: 'emailTaken' }, 409)
        }
        return jsonResponse({ error: 'notFound' }, 404)
      }),
    )

    render(<App />)
    fireEvent.click(await screen.findByRole('button', { name: 'Üyeler' }))
    fireEvent.change(await screen.findByLabelText('E-posta'), { target: { value: 'ada@example.com' } })
    fireEvent.click(screen.getByRole('button', { name: 'Davet oluştur' }))
    expect(await screen.findByText('Bu e-posta kullanılamıyor.')).toBeInTheDocument()
    expect(screen.queryByText(/Notus|başka kurum/i)).not.toBeInTheDocument()
  })

  it('App_WhenLastOwnerRoleChange_ShowsKeepOwner', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn(async (input: RequestInfo, init?: RequestInit) => {
        const url = String(input)
        if (url.endsWith('/availability')) {
          return jsonResponse({ status: 'available' })
        }
        if (url.endsWith('/session/refresh')) {
          return jsonResponse({
            accessToken: 'token',
            organizationName: 'Boreas',
            tenantId: '11111111-1111-1111-1111-111111111111',
            role: 'Owner',
          })
        }
        if (url.endsWith('/members')) {
          return jsonResponse({
            members: [{ id: 'm1', name: 'Ada', email: 'ada@example.com', role: 'Owner' }],
            pendingInvitations: [],
          })
        }
        if (url.includes('/members/') && url.endsWith('/role') && init?.method === 'POST') {
          return jsonResponse({ error: 'lastOwner' }, 409)
        }
        return jsonResponse({ error: 'notFound' }, 404)
      }),
    )

    render(<App />)
    fireEvent.click(await screen.findByRole('button', { name: 'Üyeler' }))
    fireEvent.change(await screen.findByLabelText('Rol ada@example.com'), { target: { value: 'Viewer' } })
    expect(await screen.findByText('Kurumda en az bir Sahip kalmalı.')).toBeInTheDocument()
  })

  it('App_WhenSignedInOpensInvite_AsksToSignOut', async () => {
    window.history.replaceState({}, '', '/?davet=invite-token')
    const fetchMock = vi.fn(async (input: RequestInfo, init?: RequestInit) => {
      void init
      const url = String(input)
      if (url.endsWith('/availability')) {
        return jsonResponse({ status: 'available' })
      }
      if (url.endsWith('/session/refresh')) {
        return jsonResponse({
          accessToken: 'token',
          organizationName: 'Boreas',
          tenantId: '11111111-1111-1111-1111-111111111111',
          role: 'Owner',
        })
      }
      return jsonResponse({ error: 'notFound' }, 404)
    })
    vi.stubGlobal('fetch', fetchMock)

    render(<App />)
    expect(await screen.findByText('Daveti kabul etmek için önce çıkış yapın.')).toBeInTheDocument()
    expect(screen.queryByRole('heading', { name: 'Daveti kabul et' })).not.toBeInTheDocument()
    expect(fetchMock.mock.calls.some(([input, init]) => String(input).includes('/invites/') && init?.method === 'POST')).toBe(
      false,
    )
  })

  it('App_WhenInviteAcceptRateLimited_ShowsRetryLater', async () => {
    window.history.replaceState({}, '', '/?davet=invite-token')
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
        if (url.includes('/invites/') && init?.method !== 'POST') {
          return jsonResponse({ organizationName: 'Boreas', email: 'can@example.com', role: 'Sales' })
        }
        if (url.includes('/invites/') && init?.method === 'POST') {
          return jsonResponse({ error: 'rateLimited' }, 429)
        }
        return jsonResponse({ error: 'notFound' }, 404)
      }),
    )

    render(<App />)
    fireEvent.change(await screen.findByLabelText('Ad'), { target: { value: 'Can' } })
    fireEvent.change(screen.getByLabelText('Parola'), { target: { value: 'password1' } })
    fireEvent.click(screen.getByRole('button', { name: 'Katıl' }))
    expect(await screen.findByText('Daha sonra yeniden deneyin.')).toBeInTheDocument()
  })

  it('App_WhenInviteCopyFails_ShowsSelectAndCopy', async () => {
    Object.defineProperty(navigator, 'clipboard', {
      value: { writeText: vi.fn().mockRejectedValue(new Error('denied')) },
      configurable: true,
    })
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
            role: 'Owner',
          })
        }
        if (url.endsWith('/members')) {
          return jsonResponse({
            members: [{ id: 'm1', name: 'Ada', email: 'ada@example.com', role: 'Owner' }],
            pendingInvitations: [{ id: 'i1', email: 'can@example.com', role: 'Sales', token: 'invite-token' }],
          })
        }
        return jsonResponse({ error: 'notFound' }, 404)
      }),
    )

    render(<App />)
    fireEvent.click(await screen.findByRole('button', { name: 'Üyeler' }))
    fireEvent.click(await screen.findByRole('button', { name: 'Bağlantıyı kopyala' }))
    expect(await screen.findByText('Bağlantıyı seçip kopyalayın.')).toBeInTheDocument()
    expect(screen.getByText(/davet=invite-token/)).toBeInTheDocument()
  })
})
