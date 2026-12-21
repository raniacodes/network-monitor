import type { Outage } from './api'

function howLong(start: string, end: string | null) {
  const until = end ? new Date(end).getTime() : Date.now()
  const seconds = Math.max(0, Math.round((until - new Date(start).getTime()) / 1000))
  if (seconds < 60) return `${seconds} sec`

  const minutes = Math.floor(seconds / 60)
  if (minutes < 60) return `${minutes} min`

  const hours = Math.floor(minutes / 60)
  if (hours < 24) return `${hours} h ${minutes % 60} min`
  return `${Math.floor(hours / 24)} d ${hours % 24} h`
}

function when(time: string) {
  return new Date(time).toLocaleString([], { month: 'short', day: 'numeric', hour: 'numeric', minute: '2-digit' })
}

export default function OutageList({ outages }: { outages: Outage[] }) {
  return (
    <section>
      <h2>Outages</h2>
      {outages.length === 0 ? (
        <p>None so far.</p>
      ) : (
        <table>
          <thead>
            <tr>
              <th>Name</th>
              <th>Went down</th>
              <th>Came back</th>
              <th className="number">Lasted</th>
              <th>Reason</th>
            </tr>
          </thead>
          <tbody>
            {outages.map((o) => (
              <tr key={o.id}>
                <td>{o.deviceName}</td>
                <td>{when(o.startedAt)}</td>
                <td>{o.endedAt ? when(o.endedAt) : <span className="status down">Not yet</span>}</td>
                <td className="number">{howLong(o.startedAt, o.endedAt)}</td>
                <td>{o.reason}</td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </section>
  )
}
