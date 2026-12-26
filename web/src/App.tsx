import { useEffect, useState, type FormEvent } from 'react'
import './App.css'
import {
  apiFetch,
  inviteLink,
  inviteTokenFromLocation,
  readSession,
  roleLabel,
  setAccessToken,
} from './session.ts'

type ScreenState =
  | 'loading'
  | 'error'
  | 'signIn'
  | 'create'
  | 'empty'
  | 'members'
  | 'inviteAccept'
  | 'inviteInvalid'
  | 'inviteSignedIn'
  | 'inviteRateLimited'

type Member = { id: string; name: string; email: string; role: string }
type PendingInvite = { id: string; email: string; role: string; token: string }
type InvitePreview = { organizationName: string; email: string; role: string }

function previewState(): ScreenState | null {
  if (import.meta.env.VITE_LAYOUT_PREVIEW !== 'true') {
    return null
  }

  const value = new URLSearchParams(window.location.search).get('ui')
  if (
    value === 'signIn' ||
    value === 'create' ||
    value === 'empty' ||
    value === 'loading' ||
    value === 'error' ||
    value === 'members' ||
    value === 'inviteAccept' ||
    value === 'inviteInvalid' ||
    value === 'inviteRateLimited'
  ) {
    return value
  }
  return null
}

function App() {
  const preview = previewState()
  const [state, setState] = useState<ScreenState>(preview ?? 'loading')
  const [organizationName, setOrganizationName] = useState(preview === 'empty' || preview === 'members' ? 'Boreas' : '')
  const [role, setRole] = useState(preview === 'empty' || preview === 'members' ? 'Owner' : '')
  const [signInError, setSignInError] = useState(false)
  const [createError, setCreateError] = useState<'invalid' | 'taken' | null>(null)
  const [members, setMembers] = useState<Member[]>(
    preview === 'members' ? [{ id: '1', name: 'Ada', email: 'ada@example.com', role: 'Owner' }] : [],
  )
  const [pending, setPending] = useState<PendingInvite[]>(
    preview === 'members'
      ? [{ id: '2', email: 'can@example.com', role: 'Sales', token: 'preview-token' }]
      : [],
  )
  const [inviteError, setInviteError] = useState<'invalid' | 'taken' | null>(null)
  const [createdLink, setCreatedLink] = useState(preview === 'members' ? inviteLink('preview-token') : '')
  const [copyMessage, setCopyMessage] = useState('')
  const [roleError, setRoleError] = useState(false)
  const [invitePreview, setInvitePreview] = useState<InvitePreview | null>(
    preview === 'inviteAccept'
      ? { organizationName: 'Boreas', email: 'can@example.com', role: 'Sales' }
      : null,
  )
  const [acceptError, setAcceptError] = useState(false)

  const applySession = (session: { organizationName: string; role: string }) => {
    setOrganizationName(session.organizationName)
    setRole(session.role)
    setState('empty')
  }

  const loadMembers = async () => {
    const response = await apiFetch('/members')
    if (!response.ok) {
      setState('empty')
      return
    }
    const body = (await response.json()) as { members: Member[]; pendingInvitations: PendingInvite[] }
    setMembers(body.members)
    setPending(body.pendingInvitations)
    setState('members')
  }

  useEffect(() => {
    if (preview) {
      return
    }

    let cancelled = false

    const boot = async () => {
      try {
        const availability = await apiFetch('/availability')
        if (cancelled) {
          return
        }
        if (!availability.ok) {
          setState('error')
          return
        }
        const body: unknown = await availability.json()
        const available =
          typeof body === 'object' &&
          body !== null &&
          'status' in body &&
          (body as { status: unknown }).status === 'available'
        if (!available) {
          setState('error')
          return
        }

        const refreshed = await apiFetch('/session/refresh', { method: 'POST' })
        if (cancelled) {
          return
        }
        const session = await readSession(refreshed)
        const token = inviteTokenFromLocation()
        if (token) {
          if (session) {
            setOrganizationName(session.organizationName)
            setRole(session.role)
            setState('inviteSignedIn')
            return
          }
          const previewResponse = await apiFetch(`/invites/${encodeURIComponent(token)}`)
          if (cancelled) {
            return
          }
          if (previewResponse.status === 429) {
            setState('inviteRateLimited')
            return
          }
          if (!previewResponse.ok) {
            setState('inviteInvalid')
            return
          }
          const inviteBody = (await previewResponse.json()) as InvitePreview
          setInvitePreview(inviteBody)
          setState('inviteAccept')
          return
        }
        if (session) {
          applySession(session)
          return
        }
        setState('signIn')
      } catch {
        if (!cancelled) {
          setState('error')
        }
      }
    }

    void boot()
    return () => {
      cancelled = true
    }
  }, [preview])

  const onSignIn = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    setSignInError(false)
    const data = new FormData(event.currentTarget)
    const response = await apiFetch('/session', {
      method: 'POST',
      body: JSON.stringify({
        email: String(data.get('email') ?? ''),
        password: String(data.get('password') ?? ''),
      }),
    })
    const session = await readSession(response)
    if (!session) {
      setSignInError(true)
      return
    }
    applySession(session)
  }

  const onCreate = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    setCreateError(null)
    const data = new FormData(event.currentTarget)
    const response = await apiFetch('/organizations', {
      method: 'POST',
      body: JSON.stringify({
        organizationName: String(data.get('organizationName') ?? ''),
        personName: String(data.get('personName') ?? ''),
        email: String(data.get('email') ?? ''),
        password: String(data.get('password') ?? ''),
      }),
    })
    if (response.status === 409) {
      setCreateError('taken')
      return
    }
    const session = await readSession(response)
    if (!session) {
      setCreateError('invalid')
      return
    }
    applySession(session)
  }

  const onSignOut = async () => {
    await apiFetch('/session/sign-out', { method: 'POST' })
    setAccessToken(null)
    setOrganizationName('')
    setRole('')
    setState('signIn')
  }

  const onInvite = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    setInviteError(null)
    setCopyMessage('')
    const data = new FormData(event.currentTarget)
    const response = await apiFetch('/invitations', {
      method: 'POST',
      body: JSON.stringify({
        email: String(data.get('email') ?? ''),
        role: String(data.get('role') ?? ''),
      }),
    })
    if (response.status === 409) {
      setInviteError('taken')
      return
    }
    if (!response.ok) {
      setInviteError('invalid')
      return
    }
    const body = (await response.json()) as { token: string }
    setCreatedLink(inviteLink(body.token))
    await loadMembers()
  }

  const copyLink = async (token: string) => {
    const link = inviteLink(token)
    setCreatedLink(link)
    try {
      await navigator.clipboard.writeText(link)
      setCopyMessage('Bağlantı kopyalandı.')
    } catch {
      setCopyMessage('Bağlantıyı seçip kopyalayın.')
    }
  }

  const onRevoke = async (id: string) => {
    await apiFetch(`/invitations/${id}/revoke`, { method: 'POST' })
    await loadMembers()
  }

  const onRoleChange = async (id: string, nextRole: string) => {
    setRoleError(false)
    const response = await apiFetch(`/members/${id}/role`, {
      method: 'POST',
      body: JSON.stringify({ role: nextRole }),
    })
    if (response.status === 409) {
      setRoleError(true)
      return
    }
    await loadMembers()
  }

  const onAccept = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    setAcceptError(false)
    const token = inviteTokenFromLocation()
    const data = new FormData(event.currentTarget)
    const response = await apiFetch(`/invites/${encodeURIComponent(token ?? '')}/accept`, {
      method: 'POST',
      body: JSON.stringify({
        name: String(data.get('personName') ?? ''),
        password: String(data.get('password') ?? ''),
      }),
    })
    if (response.status === 429) {
      setState('inviteRateLimited')
      return
    }
    if (response.status === 400) {
      setAcceptError(true)
      return
    }
    const session = await readSession(response)
    if (!session) {
      setState('inviteInvalid')
      return
    }
    window.history.replaceState({}, '', '/')
    applySession(session)
  }

  const copyCreatedLink = async () => {
    try {
      await navigator.clipboard.writeText(createdLink)
      setCopyMessage('Bağlantı kopyalandı.')
    } catch {
      setCopyMessage('Bağlantıyı seçip kopyalayın.')
    }
  }

  return (
    <main className="shell" tabIndex={0}>
      <h1>Şirket Karnesi</h1>
      {state === 'loading' ? <p>Yükleniyor…</p> : null}
      {state === 'error' ? <p>Hizmete şu an ulaşılamıyor.</p> : null}
      {state === 'signIn' ? (
        <form onSubmit={onSignIn} noValidate>
          <label>
            E-posta
            <input name="email" type="email" autoComplete="username" />
          </label>
          <label>
            Parola
            <input name="password" type="password" autoComplete="current-password" />
          </label>
          {signInError ? <p>Giriş bilgileri hatalı.</p> : null}
          <button type="submit">Giriş yap</button>
          <button type="button" onClick={() => setState('create')}>
            Kurum oluştur
          </button>
        </form>
      ) : null}
      {state === 'create' ? (
        <form onSubmit={onCreate} noValidate>
          <label>
            Kurum adı
            <input name="organizationName" />
          </label>
          <label>
            Ad
            <input name="personName" />
          </label>
          <label>
            E-posta
            <input name="email" type="email" autoComplete="username" />
          </label>
          <label>
            Parola
            <input name="password" type="password" autoComplete="new-password" />
          </label>
          {createError === 'invalid' ? <p>Bilgileri kontrol edin.</p> : null}
          {createError === 'taken' ? <p>Bu e-posta kullanılamıyor.</p> : null}
          <button type="submit">Kurumu oluştur</button>
          <button type="button" onClick={() => setState('signIn')}>
            Giriş yap
          </button>
        </form>
      ) : null}
      {state === 'empty' ? (
        <>
          <p>{organizationName}</p>
          <p>Karne için henüz veri yok.</p>
          {role === 'Owner' ? (
            <button type="button" onClick={() => void loadMembers()}>
              Üyeler
            </button>
          ) : null}
          <button type="button" onClick={() => void onSignOut()}>
            Çıkış
          </button>
        </>
      ) : null}
      {state === 'members' ? (
        <>
          <h2>Üyeler</h2>
          <ul>
            {members.map((member) => (
              <li key={member.id}>
                {member.name} {member.email} {roleLabel(member.role)}
                <label>
                  Rol
                  <select
                    aria-label={`Rol ${member.email}`}
                    value={member.role}
                    onChange={(event) => void onRoleChange(member.id, event.target.value)}
                  >
                    <option value="Owner">Sahip</option>
                    <option value="Sales">Satış</option>
                    <option value="Finance">Finans</option>
                    <option value="Viewer">İzleyici</option>
                  </select>
                </label>
              </li>
            ))}
          </ul>
          {roleError ? <p>Kurumda en az bir Sahip kalmalı.</p> : null}
          <h2>Bekleyen davetler</h2>
          {pending.length === 0 ? <p>Bekleyen davet yok.</p> : null}
          <ul>
            {pending.map((invite) => (
              <li key={invite.id}>
                {invite.email} {roleLabel(invite.role)}
                <button type="button" onClick={() => void copyLink(invite.token)}>
                  Bağlantıyı kopyala
                </button>
                <button type="button" onClick={() => void onRevoke(invite.id)}>
                  İptal
                </button>
              </li>
            ))}
          </ul>
          <form onSubmit={onInvite} noValidate>
            <label>
              E-posta
              <input name="email" type="email" />
            </label>
            <label>
              Rol
              <select name="role" defaultValue="Sales">
                <option value="Owner">Sahip</option>
                <option value="Sales">Satış</option>
                <option value="Finance">Finans</option>
                <option value="Viewer">İzleyici</option>
              </select>
            </label>
            {inviteError === 'invalid' ? <p>Bilgileri kontrol edin.</p> : null}
            {inviteError === 'taken' ? <p>Bu e-posta kullanılamıyor.</p> : null}
            <button type="submit">Davet oluştur</button>
          </form>
          {createdLink ? (
            <>
              <p>{createdLink}</p>
              <button type="button" onClick={() => void copyCreatedLink()}>
                Bağlantıyı kopyala
              </button>
            </>
          ) : null}
          {copyMessage ? <p>{copyMessage}</p> : null}
          <button type="button" onClick={() => setState('empty')}>
            Şirket Karnesi
          </button>
        </>
      ) : null}
      {state === 'inviteAccept' && invitePreview ? (
        <form onSubmit={onAccept} noValidate>
          <h2>Daveti kabul et</h2>
          <p>{invitePreview.organizationName}</p>
          <p>{invitePreview.email}</p>
          <p>{roleLabel(invitePreview.role)}</p>
          <label>
            Ad
            <input name="personName" />
          </label>
          <label>
            Parola
            <input name="password" type="password" autoComplete="new-password" />
          </label>
          {acceptError ? <p>Bilgileri kontrol edin.</p> : null}
          <button type="submit">Katıl</button>
        </form>
      ) : null}
      {state === 'inviteInvalid' ? <p>Bu davet kullanılamıyor.</p> : null}
      {state === 'inviteRateLimited' ? <p>Daha sonra yeniden deneyin.</p> : null}
      {state === 'inviteSignedIn' ? <p>Daveti kabul etmek için önce çıkış yapın.</p> : null}
    </main>
  )
}

export default App
