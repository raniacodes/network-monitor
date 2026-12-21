import { useEffect, useState } from 'react'
import { isLoggedIn, logOut, whenLoggedOut } from './api'
import Dashboard from './Dashboard'
import Login from './Login'

export default function App() {
  // null while we're still finding out
  const [loggedIn, setLoggedIn] = useState<boolean | null>(null)
  const [error, setError] = useState('')

  useEffect(() => {
    whenLoggedOut(() => setLoggedIn(false))
    isLoggedIn()
      .then(setLoggedIn)
      .catch(() => setError("Can't reach the API. Start it, then refresh this page."))
  }, [])

  async function leave() {
    try {
      await logOut()
      setLoggedIn(false)
    } catch {
      alert("Couldn't log out. Is the API running?")
    }
  }

  if (error) return <main><p className="error" role="alert">{error}</p></main>
  if (loggedIn === null) return null
  return loggedIn ? <Dashboard onLogOut={leave} /> : <Login onLoggedIn={() => setLoggedIn(true)} />
}
