import { useEffect, useState } from 'react'
import { CartesianGrid, Line, LineChart, ReferenceArea, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts'
import { getHistory, type Device, type History, type HistoryPoint, type HistoryRange } from './api'

const REFRESH_MS = 30000
const LINE = '#257de0'
const OUTAGE = '#dc3c3d'
const QUIET_TEXT = '#52606b'

const RANGES: { value: HistoryRange; label: string }[] = [
  { value: 'Hour', label: 'Last hour' },
  { value: 'Day', label: 'Last day' },
  { value: 'Week', label: 'Last week' },
]

type ChartPoint = HistoryPoint & { at: number }

function ms(value: number | null) {
  return value === null ? '' : `${Math.round(value)} ms`
}

function axisTime(at: number, range: HistoryRange) {
  return range === 'Week'
    ? new Date(at).toLocaleDateString([], { month: 'short', day: 'numeric' })
    : new Date(at).toLocaleTimeString([], { hour: 'numeric', minute: '2-digit' })
}

// The chart's own labels repeat days on the week view, so pick round times ourselves
function axisTicks(from: number, to: number, range: HistoryRange) {
  const next = new Date(from)
  if (range === 'Hour') next.setMinutes(0, 0, 0)
  else next.setHours(0, 0, 0, 0)

  const ticks: number[] = []
  while (next.getTime() <= to) {
    if (next.getTime() >= from) ticks.push(next.getTime())
    if (range === 'Hour') next.setMinutes(next.getMinutes() + 10)
    else if (range === 'Day') next.setHours(next.getHours() + 3)
    else next.setDate(next.getDate() + 1)
  }
  return ticks
}

function fullTime(at: number) {
  return new Date(at).toLocaleString([], { month: 'short', day: 'numeric', hour: 'numeric', minute: '2-digit' })
}

function checksText(p: HistoryPoint) {
  if (p.checks === 0) return 'Not checked'
  return p.failed === 0 ? `${p.checks} checks, all worked` : `${p.failed} of ${p.checks} checks failed`
}

function summarize(points: HistoryPoint[]) {
  const checks = points.reduce((sum, p) => sum + p.checks, 0)
  const worked = checks - points.reduce((sum, p) => sum + p.failed, 0)
  if (checks === 0) return ''

  // Rounded down so one failure never shows up as 100%
  const percent = Math.floor((worked / checks) * 1000) / 10
  if (worked === 0) return 'Every check failed'

  // Slots don't all have the same number of checks, so weigh them
  const average = points.reduce((sum, p) => sum + (p.averageMs ?? 0) * (p.checks - p.failed), 0) / worked
  const slowest = Math.max(...points.map((p) => p.slowestMs ?? 0))
  return `Average ${ms(average)}, slowest ${ms(slowest)}, ${percent}% of checks worked`
}

function PointDetails({ point }: { point?: ChartPoint }) {
  if (!point) return null
  return (
    <div className="chart-details">
      {point.averageMs !== null && <strong>{ms(point.averageMs)}</strong>}
      <span>{fullTime(point.at)}</span>
      {point.slowestMs !== null && <span>Slowest {ms(point.slowestMs)}</span>}
      <span>{checksText(point)}</span>
    </div>
  )
}

export default function SpeedChart({ device }: { device: Device }) {
  const [range, setRange] = useState<HistoryRange>('Hour')
  const [history, setHistory] = useState<{ range: HistoryRange; data: History } | null>(null)
  const [error, setError] = useState('')

  useEffect(() => {
    // Clicking around quickly can make answers arrive out of order
    let ignore = false

    async function load() {
      try {
        const data = await getHistory(device.id, range)
        if (ignore) return
        setHistory({ range, data })
        setError('')
      } catch {
        if (!ignore) setError("Couldn't load the chart.")
      }
    }

    void load()
    const timer = setInterval(load, REFRESH_MS)
    return () => {
      ignore = true
      clearInterval(timer)
    }
  }, [device.id, range])

  const points: ChartPoint[] = history?.data.points.map((p) => ({ ...p, at: new Date(p.time).getTime() })) ?? []
  const from = history ? new Date(history.data.from).getTime() : 0
  const to = history ? new Date(history.data.to).getTime() : 0
  const summary = summarize(points)

  // A line needs two points, so one on its own would be invisible
  function loneDot({ cx, cy, index }: { cx?: number; cy?: number; index?: number }) {
    const i = index ?? 0
    const alone = points[i]?.averageMs != null && points[i - 1]?.averageMs == null && points[i + 1]?.averageMs == null
    return alone ? <circle key={i} cx={cx} cy={cy} r={4} fill={LINE} /> : <g key={i} />
  }

  return (
    <section>
      <div className="chart-top">
        <h2>{device.name} response time</h2>
        <div className="ranges">
          {RANGES.map((r) => (
            <button key={r.value} aria-pressed={range === r.value} onClick={() => setRange(r.value)}>
              {r.label}
            </button>
          ))}
        </div>
      </div>

      {error && <p className="error" role="alert">{error}</p>}
      {history && !summary && <p>No checks in this time. Is the checker running?</p>}

      {history && summary && (
        <div className={history.range === range ? 'chart' : 'chart loading'}>
          <p>{summary}</p>
          <ResponsiveContainer width="100%" height={260}>
            <LineChart data={points} margin={{ top: 8, right: 16, bottom: 0, left: 0 }}>
              <CartesianGrid vertical={false} stroke="#dfe4e7" />
              <XAxis
                dataKey="at"
                type="number"
                domain={[from, to]}
                scale="time"
                ticks={axisTicks(from, to, history.range)}
                tickFormatter={(at: number) => axisTime(at, history.range)}
                minTickGap={16}
                tick={{ fontSize: 13, fill: QUIET_TEXT }}
                stroke="#dfe4e7"
              />
              <YAxis
                domain={[0, 'auto']}
                allowDecimals={false}
                width={70}
                tickFormatter={(value: number) => `${value} ms`}
                tick={{ fontSize: 13, fill: QUIET_TEXT }}
                axisLine={false}
                tickLine={false}
              />
              {history.data.outages.map((o) => (
                <ReferenceArea
                  key={o.id}
                  x1={Math.max(from, new Date(o.startedAt).getTime())}
                  x2={o.endedAt ? new Date(o.endedAt).getTime() : to}
                  fill={OUTAGE}
                  fillOpacity={0.15}
                  // The outline keeps a short outage visible on the week view
                  stroke={OUTAGE}
                  strokeOpacity={0.5}
                />
              ))}
              <Tooltip
                filterNull={false}
                isAnimationActive={false}
                content={({ active, label }) =>
                  active ? <PointDetails point={points.find((p) => p.at === label)} /> : null
                }
              />
              <Line
                dataKey="averageMs"
                stroke={LINE}
                strokeWidth={2}
                dot={loneDot}
                activeDot={{ r: 4 }}
                isAnimationActive={false}
              />
            </LineChart>
          </ResponsiveContainer>
          <p className="chart-key">
            <span className="key-line" /> Average response
            {history.data.outages.length > 0 && <><span className="key-outage" /> Outage</>}
          </p>
          <details>
            <summary>Show as a table</summary>
            <table>
              <thead>
                <tr>
                  <th>Time</th>
                  <th className="number">Average</th>
                  <th className="number">Slowest</th>
                  <th>Checks</th>
                </tr>
              </thead>
              <tbody>
                {points.filter((p) => p.checks > 0).reverse().map((p) => (
                  <tr key={p.at}>
                    <td>{fullTime(p.at)}</td>
                    <td className="number">{ms(p.averageMs)}</td>
                    <td className="number">{ms(p.slowestMs)}</td>
                    <td>{checksText(p)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </details>
        </div>
      )}
    </section>
  )
}
