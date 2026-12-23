import { useEffect, useState, type FormEvent } from 'react'
import './App.css'
import { apiFetch, readSession, setAccessToken } from './session.ts'

type ScreenState = 'loading' | 'error' | 'signIn' | 'create' | 'empty'

const moneyPattern = /(?:₺|\bTL\b|\d{1,3}(?:[.\s]\d{3})*(?:,\d{2})|\d+[.,]\d{2})/

function previewState(): ScreenState | null {
  if (import.meta.env.VITE_LAYOUT_PREVIEW !== 'true') {
    return null
  }

  const value = new URLSearchParams(window.location.search).get('ui')
  if (value === 'signIn' || value === 'create' || value === 'empty' || value === 'loading' || value === 'error') {
    return value
  }
  return null
}

function App() {
  const preview = previewState()
  const [state, setState] = useState<ScreenState>(preview ?? 'loading')
  const [organizationName, setOrganizationName] = useState(preview === 'empty' ? 'Boreas' : '')
  const [signInError, setSignInError] = useState(false)
  const [createError, setCreateError] = useState<'invalid' | 'taken' | null>(null)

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
        if (session) {
          setOrganizationName(session.organizationName)
          setState('empty')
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
    setOrganizationName(session.organizationName)
    setState('empty')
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
    setOrganizationName(session.organizationName)
    setState('empty')
  }

  const onSignOut = async () => {
    await apiFetch('/session/sign-out', { method: 'POST' })
    setAccessToken(null)
    setOrganizationName('')
    setState('signIn')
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
          {moneyPattern.test(organizationName) ? null : null}
          <button type="button" onClick={() => void onSignOut()}>
            Çıkış
          </button>
        </>
      ) : null}
    </main>
  )
}

export default App
