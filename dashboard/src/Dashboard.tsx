import { lazy, Suspense, useCallback, useEffect, useState } from 'react'
import AddDevice from './AddDevice'
import { getDevices, getOutages, removeDevice, type Device, type Outage } from './api'
import OutageList from './OutageList'

// The chart library is big, so only load it once someone opens a chart
const SpeedChart = lazy(() => import('./SpeedChart'))

const REFRESH_MS = 5000

function summarize(devices: Device[]) {
  const down = devices.filter((d) => d.status === 'Down').length
  const unknown = devices.filter((d) => d.status === 'Unknown').length

  if (devices.length === 0) return ''
  if (down > 0) return `${down} of ${devices.length} down`
  // No news isn't good news
  if (unknown > 0) return `${unknown} of ${devices.length} not checked recently. Is the checker running?`
  return 'Nothing is down'
}

export default function Dashboard({ onLogOut }: { onLogOut: () => void }) {
  const [devices, setDevices] = useState<Device[] | null>(null)
  const [outages, setOutages] = useState<Outage[]>([])
  const [selectedId, setSelectedId] = useState<number | null>(null)
  const [error, setError] = useState('')

  const refresh = useCallback(async () => {
    try {
      const [newDevices, newOutages] = await Promise.all([getDevices(), getOutages()])
      setDevices(newDevices)
      setOutages(newOutages)
      setError('')
    } catch {
      setError("Can't reach the API, so this may be out of date.")
    }
  }, [])

  useEffect(() => {
    void refresh()
    const timer = setInterval(refresh, REFRESH_MS)
    return () => clearInterval(timer)
  }, [refresh])

  async function remove(device: Device) {
    if (!confirm(`Remove ${device.name} and its history?`)) return
    try {
      await removeDevice(device.id)
    } catch (e) {
      setError((e as Error).message)
      return
    }
    void refresh()
  }

  const selected = devices?.find((d) => d.id === selectedId)
  const summary = devices ? summarize(devices) : ''

  return (
    <main>
      <header>
        <h1>Network monitor</h1>
        <div>
          {summary && <p>{summary}</p>}
          <button className="link" onClick={onLogOut}>Log out</button>
        </div>
      </header>

      {error && <p className="error" role="alert">{error}</p>}

      <AddDevice onAdded={refresh} />

      {devices?.length === 0 && <p>Nothing to watch yet. Add a device above.</p>}

      {devices && devices.length > 0 && (
        <table>
          <thead>
            <tr>
              <th>Status</th>
              <th>Name</th>
              <th>Address</th>
              <th className="number">Response</th>
              <th>Last checked</th>
              <th></th>
            </tr>
          </thead>
          <tbody>
            {devices.map((d) => (
              <tr key={d.id}>
                <td>
                  <span className={`status ${d.status.toLowerCase()}`}>{d.status}</span>
                </td>
                <td>
                  <button className="name" aria-expanded={d.id === selectedId} onClick={() => setSelectedId(d.id === selectedId ? null : d.id)}>
                    {d.name}
                  </button>
                </td>
                <td className="address">{d.target}</td>
                <td className="number">
                  {d.lastError ?? (d.lastResponseMs === null ? '' : `${d.lastResponseMs} ms`)}
                </td>
                <td>{d.lastCheckedAt ? new Date(d.lastCheckedAt).toLocaleTimeString() : 'Never'}</td>
                <td>
                  <button className="link" onClick={() => remove(d)}>Remove</button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      )}

      {selected && (
        <Suspense fallback={<p>Loading the chart...</p>}>
          <SpeedChart key={selected.id} device={selected} />
        </Suspense>
      )}

      {devices && devices.length > 0 && <OutageList outages={outages} />}
    </main>
  )
}
