import { useState, type FormEvent } from 'react'
import { Dialog } from '../Dialog'
import { discover, registerProject, type Project, type Discovery } from './api'

export function Register({ close, saved }: { close: () => void; saved: (project: Project) => void }) {
  const [busy, setBusy] = useState(false)
  const [problem, setProblem] = useState('')
  const [source, setSource] = useState('Manual')
  const [folder, setFolder] = useState('')
  const [results, setResults] = useState<Discovery>()
  const [selection, select] = useState('')
  const [filter, search] = useState('')

  async function load(mode: string, path = '') {
    setSource(mode)
    setProblem('')
    setResults(undefined)
    search('')
    select('')
    if (mode === 'Manual' || mode === 'Idea') return
    setBusy(true)
    try {
      setResults(await discover(mode === 'GitHub', path))
    } catch (error) {
      setProblem((error as Error).message)
    } finally {
      setBusy(false)
    }
  }
  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const form = new FormData(event.currentTarget)
    setBusy(true)
    setProblem('')
    try {
      const local = source === 'Local'
      saved(
        await registerProject(
          local ? '' : selection.trim(),
          String(form.get('goal')).trim(),
          local ? selection : undefined,
          String(form.get('name') || '').trim()
        )
      )
    } catch (error) {
      setProblem((error as Error).message)
      setBusy(false)
    }
  }
  const items =
    results?.checkouts.map((c) => ({ key: c.path, label: c.repository || c.name, hint: c.path })) ?? []
  for (const name of results?.repositories ?? []) items.push({ key: name, label: name, hint: 'GitHub' })
  const matches = items.filter(
    (x) =>
      x.key.toLowerCase().includes(filter.toLowerCase()) ||
      x.label.toLowerCase().includes(filter.toLowerCase())
  )
  return (
    <Dialog title="Add project" close={close}>
      <div className="choices">
        {['Idea', 'Manual', 'Local', 'GitHub'].map((mode) => (
          <button disabled={busy} key={mode} aria-pressed={source === mode} onClick={() => load(mode)}>
            {mode}
          </button>
        ))}
      </div>
      {source === 'Local' && (
        <div className="row">
          <input
            aria-label="Local folder"
            value={folder}
            onChange={(e) => setFolder(e.target.value)}
            placeholder="Absolute folder path"
          />
          <button disabled={busy} onClick={() => load(source, folder)}>
            Scan
          </button>
        </div>
      )}
      {results && (
        <>
          <p className="small">
            {results.account
              ? 'Signed in as ' + results.account
              : 'Select a checkout or scan an exact folder.'}{' '}
            {results.notice}
          </p>
          <input
            aria-label="Filter repositories"
            placeholder="Filter repositories…"
            value={filter}
            onChange={(e) => search(e.target.value)}
          />
          <div className="picker">
            {matches.map((item) => (
              <button key={item.key} aria-pressed={selection === item.key} onClick={() => select(item.key)}>
                <strong>{item.label}</strong>
                <small>{item.hint}</small>
              </button>
            ))}
            {!matches.length && <p>No matches. Check your search or host access.</p>}
          </div>
        </>
      )}
      {busy && <p role="status">Working…</p>}
      <form onSubmit={submit}>
        <label>
          Application name
          <input
            name="name"
            maxLength={100}
            required={source === 'Idea'}
            placeholder={
              source === 'Idea' ? 'Name your new project' : 'Optional · distinguish shared repositories'
            }
          />
        </label>
        {source === 'Manual' && (
          <label>
            GitHub repository
            <input
              name="repository"
              placeholder="owner/repository"
              required
              maxLength={140}
              value={selection}
              onChange={(e) => select(e.target.value)}
            />
          </label>
        )}
        <label>
          Project goal
          <textarea
            name="goal"
            placeholder="What should this project accomplish?"
            required
            maxLength={1000}
          />
        </label>
        {problem && <p role="alert">{problem}</p>}
        <div className="actions">
          <button type="button" onClick={close}>
            Cancel
          </button>
          <button className="primary" disabled={busy || (source !== 'Idea' && !selection)}>
            Save project
          </button>
        </div>
      </form>
    </Dialog>
  )
}
