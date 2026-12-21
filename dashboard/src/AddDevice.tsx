import { useState, type FormEvent } from 'react'
import { addDevice, type CheckType } from './api'

const EXAMPLES: Record<CheckType, string> = {
  Ping: '192.168.1.1',
  Http: 'https://example.com',
  Tcp: '192.168.1.10:1433',
}

export default function AddDevice({ onAdded }: { onAdded: () => void }) {
  const [name, setName] = useState('')
  const [target, setTarget] = useState('')
  const [checkType, setCheckType] = useState<CheckType>('Ping')
  const [error, setError] = useState('')

  async function submit(event: FormEvent) {
    event.preventDefault()
    try {
      await addDevice(name, target, checkType)
      setName('')
      setTarget('')
      setError('')
      onAdded()
    } catch (e) {
      setError((e as Error).message)
    }
  }

  return (
    <form className="add" onSubmit={submit}>
      <label>
        Name
        <input value={name} onChange={(e) => setName(e.target.value)} maxLength={100} required />
      </label>
      <label>
        Check
        <select value={checkType} onChange={(e) => setCheckType(e.target.value as CheckType)}>
          <option value="Ping">Ping</option>
          <option value="Http">Website</option>
          <option value="Tcp">Port</option>
        </select>
      </label>
      <label className="grow">
        Address
        <input
          value={target}
          onChange={(e) => setTarget(e.target.value)}
          placeholder={EXAMPLES[checkType]}
          maxLength={300}
          required
        />
      </label>
      <button type="submit">Add</button>
      {error && <p className="error" role="alert">{error}</p>}
    </form>
  )
}
