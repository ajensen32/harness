import { useEffect, useState } from 'react'
import { Check, Plus, RefreshCw, X } from 'lucide-react'
import { discover, type Discovery } from './api'

type Props = {
  values: string[]
  change: (names: string[], account?: string) => void
  account?: string
  primary?: boolean
}
export function RepositoryPicker({ values, change, account, primary = false }: Props) {
  const [term, search] = useState('')
  const [results, set] = useState<Discovery>()
  const [problem, fail] = useState('')
  const [revision, refresh] = useState(0)
  const [loading, load] = useState(false)
  const normalized = term.trim().toLowerCase()
  useEffect(() => {
    const ctrl = new AbortController()
    load(true)
    fail('')
    discover(true, '', ctrl.signal)
      .then((data) => {
        if (ctrl.signal.aborted) return
        if (account && data.account?.toLowerCase() !== account.toLowerCase()) {
          set(undefined)
          fail('Switch GitHub to ' + account + ' to list repositories for this project.')
          return
        }
        set(data)
      })
      .catch((e) => {
        if (!ctrl.signal.aborted) fail(e.message)
      })
      .finally(() => {
        if (!ctrl.signal.aborted) load(false)
      })
    return () => ctrl.abort()
  }, [revision, account])
  const matches = results?.repositories.filter((s) => s.toLowerCase().includes(normalized)) || []
  const includes = (v: string) => values.some((s) => s.toLowerCase() === v.toLowerCase())
  function toggle(v: string) {
    if (!v) return
    change(
      includes(v) ? values.filter((s) => s.toLowerCase() !== v.toLowerCase()) : [...values, v],
      results?.account
    )
    search('')
  }
  return (
    <div className="repo-picker">
      <div className="row">
        <small>
          {loading
            ? 'Loading repositories…'
            : results?.account
              ? 'GitHub · ' + results.account
              : 'Enter a repository manually'}
        </small>
        <button
          type="button"
          className="subtle"
          disabled={loading}
          onClick={() => refresh((r) => r + 1)}
          aria-label="Refresh repositories"
        >
          <RefreshCw />
        </button>
      </div>
      {problem && <p className="small">{problem} You can still enter owner/name.</p>}
      <div className="row search-line">
        <input
          aria-label="GitHub repository"
          placeholder="Find a repository or enter owner/name"
          value={term}
          onChange={(e) => search(e.target.value)}
          maxLength={140}
          onKeyDown={(e) => {
            if (e.key === 'Enter') {
              e.preventDefault()
              if (normalized && !includes(normalized)) toggle(normalized)
            }
          }}
        />
        <button
          type="button"
          disabled={!normalized || includes(normalized)}
          onClick={() => toggle(normalized)}
          aria-label="Add repository"
        >
          <Plus />
        </button>
      </div>
      {!!values.length && (
        <div className="chosen">
          {values.map((v, i) => (
            <button type="button" key={v} onClick={() => toggle(v)} aria-label={'Remove ' + v}>
              {primary && i === 0 && <small>Primary</small>}
              {v}
              <X />
            </button>
          ))}
        </div>
      )}
      {results && (
        <div className="picker">
          {matches.map((name) => (
            <button type="button" key={name} aria-pressed={includes(name)} onClick={() => toggle(name)}>
              {includes(name) ? <Check /> : <Plus />}
              {name}
            </button>
          ))}
          {!matches.length && <p>No matching repositories. Enter owner/name to add one manually.</p>}
        </div>
      )}
      {primary && (
        <small>
          The first repository is primary. Add others to share this project’s plans and decisions.
        </small>
      )}
      <input type="hidden" name="pendingRepository" value={normalized} />
    </div>
  )
}
