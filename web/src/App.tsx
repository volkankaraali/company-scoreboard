import { useEffect, useState } from 'react'
import './App.css'

type ScreenState = 'loading' | 'empty' | 'error'

const apiBaseUrl = import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:5013'

function App() {
  const [state, setState] = useState<ScreenState>('loading')

  useEffect(() => {
    let cancelled = false

    const loadAvailability = async () => {
      try {
        const response = await fetch(`${apiBaseUrl}/availability`)
        if (cancelled) {
          return
        }
        if (!response.ok) {
          setState('error')
          return
        }
        const body: unknown = await response.json()
        const status =
          typeof body === 'object' &&
          body !== null &&
          'status' in body &&
          (body as { status: unknown }).status === 'available'
        setState(status ? 'empty' : 'error')
      } catch {
        if (!cancelled) {
          setState('error')
        }
      }
    }

    void loadAvailability()

    return () => {
      cancelled = true
    }
  }, [])

  return (
    <main className="shell" tabIndex={0}>
      <h1>Şirket Karnesi</h1>
      {state === 'loading' ? <p>Yükleniyor…</p> : null}
      {state === 'empty' ? <p>Karne için henüz veri yok.</p> : null}
      {state === 'error' ? <p>Hizmete şu an ulaşılamıyor.</p> : null}
    </main>
  )
}

export default App
