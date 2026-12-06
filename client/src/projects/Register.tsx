import { useEffect, useRef, useState, type FormEvent } from 'react'
import { FolderOpen, GitBranch } from 'lucide-react'
import { Dialog } from '../Dialog'
import { discover, pickFolder, registerProject, type Project, type Discovery } from './api'
import { RepositoryPicker } from './RepositoryPicker'

export function Register({ close, saved }: { close: () => void; saved: (project: Project) => void }) {
  const [source, choose] = useState('GitHub')
  const [repos, setRepos] = useState<string[]>([])
  const [account, bind] = useState<string>()
  const [folder, setFolder] = useState('')
  const [results, setResults] = useState<Discovery>()
  const [busy, work] = useState(false)
  const [problem, fail] = useState('')
  const request = useRef<AbortController | null>(null)
  useEffect(() => () => request.current?.abort(), [])
  async function browse(native: boolean) {
    const controller = new AbortController()
    request.current = controller
    work(true)
    fail('')
    try {
      const path = native ? await pickFolder(controller.signal) : folder
      if (native && !path) return
      const data = await discover(false, path || '', controller.signal)
      setResults(data)
      if (path) setFolder(path)
    } catch (e) {
      if (!controller.signal.aborted) fail((e as Error).message)
    } finally {
      work(false)
    }
  }
  async function submit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault()
    const form = new FormData(e.currentTarget)
    const pending = String(form.get('pendingRepository') || '')
    const names = source === 'GitHub' ? [...repos] : []
    if (pending && !names.length && !names.some((v) => v.toLowerCase() === pending)) names.push(pending)
    if (source === 'GitHub' && !names.length) {
      fail('Select a GitHub repository or enter a valid owner/name.')
      return
    }
    work(true)
    fail('')
    try {
      saved(
        await registerProject(
          names[0] || '',
          String(form.get('goal')).trim(),
          source === 'Local' ? folder.trim() : undefined,
          String(form.get('name') || '').trim(),
          names.slice(1),
          source === 'GitHub' ? account : undefined
        )
      )
    } catch (e) {
      fail((e as Error).message)
      work(false)
    }
  }
  return (
    <Dialog title="Add project" close={close}>
      <div className="choices">
        {['GitHub', 'Local', 'Idea'].map((mode) => (
          <button
            key={mode}
            type="button"
            disabled={busy}
            aria-pressed={source === mode}
            onClick={() => {
              choose(mode)
              fail('')
            }}
          >
            {mode === 'GitHub' ? <GitBranch /> : mode === 'Local' ? <FolderOpen /> : null}
            {mode === 'Local' ? 'Local folder' : mode}
          </button>
        ))}
      </div>
      <form onSubmit={submit}>
        {source === 'GitHub' && (
          <RepositoryPicker
            primary
            values={repos}
            account={account}
            change={(values, login) => {
              setRepos(values)
              bind(login || account)
            }}
          />
        )}
        {source === 'Local' && (
          <>
            <button type="button" disabled={busy} onClick={() => browse(true)}>
              <FolderOpen />
              Choose folder
            </button>
            <label>
              Local folder
              <input
                required
                placeholder="Absolute path on this computer"
                value={folder}
                onChange={(e) => setFolder(e.target.value)}
              />
            </label>
            <button disabled={busy} type="button" onClick={() => browse(false)}>
              Scan for repositories
            </button>
            {results && (
              <div className="picker">
                {results.checkouts.map((c) => (
                  <button
                    type="button"
                    key={c.path}
                    aria-pressed={folder === c.path}
                    onClick={() => setFolder(c.path)}
                  >
                    <strong>{c.repository || c.name}</strong>
                    <small>{c.path}</small>
                  </button>
                ))}
                <p>
                  {results.notice ||
                    (!results.checkouts.length ? 'No matching folders. Enter the full path above.' : '')}
                </p>
              </div>
            )}
          </>
        )}
        <label>
          Application name
          <input
            name="name"
            required={source === 'Idea'}
            maxLength={100}
            placeholder={
              source === 'Idea' ? 'Name your new project' : 'Optional · distinguish shared repositories'
            }
          />
        </label>
        <label>
          Project goal
          <textarea
            name="goal"
            required
            maxLength={1000}
            placeholder="What should this project accomplish?"
          />
        </label>
        {busy && <p role="status">Working…</p>}
        {problem && <p role="alert">{problem}</p>}
        <div className="actions">
          <button type="button" onClick={close}>
            Cancel
          </button>
          <button className="primary" disabled={busy}>
            Save project
          </button>
        </div>
      </form>
    </Dialog>
  )
}
