export type CheckType = 'Ping' | 'Http' | 'Tcp'
export type Status = 'Unknown' | 'Up' | 'Failing' | 'Down'

export interface Device {
  id: number
  name: string
  target: string
  checkType: CheckType
  status: Status
  lastCheckedAt: string | null
  lastResponseMs: number | null
  lastError: string | null
}

export interface Outage {
  id: number
  deviceName: string
  startedAt: string
  endedAt: string | null
  reason: string | null
}

export type HistoryRange = 'Hour' | 'Day' | 'Week'

export interface HistoryPoint {
  time: string
  averageMs: number | null
  slowestMs: number | null
  checks: number
  failed: number
}

export interface History {
  from: string
  to: string
  points: HistoryPoint[]
  outages: Outage[]
}

async function send(path: string, options?: RequestInit) {
  const response = await fetch(path, options)
  if (!response.ok) {
    const problem = await response.json().catch(() => null)
    const messages = Object.values(problem?.errors ?? {}).flat()
    throw new Error(messages.length ? messages.join(' ') : `The API returned ${response.status}`)
  }
  return response
}

export async function getDevices(): Promise<Device[]> {
  return (await send('/api/devices')).json()
}

export async function getOutages(): Promise<Outage[]> {
  return (await send('/api/outages')).json()
}

export async function getHistory(id: number, range: HistoryRange): Promise<History> {
  return (await send(`/api/devices/${id}/history?range=${range}`)).json()
}

export async function addDevice(name: string, target: string, checkType: CheckType) {
  await send('/api/devices', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ name, target, checkType }),
  })
}

export async function removeDevice(id: number) {
  await send(`/api/devices/${id}`, { method: 'DELETE' })
}
