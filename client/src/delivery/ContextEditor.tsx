import { Authority } from './Authority'
import { RepositoryPicker } from '../projects/RepositoryPicker'
import { useState } from 'react'
import { Dialog } from '../Dialog'
import type { Context, Submit } from './api'

export function ContextEditor({
  initial,
  close,
  submit,
  error,
  skills
}: {
  initial: Context
  close: () => void
  submit: Submit
  error: string
  skills: string[]
}) {
  const [value, set] = useState(initial)
  const links = value.repositories
  const [browsing, browse] = useState(false)
  return (
    <Dialog title="Project settings" close={close}>
      <form
        onSubmit={async (e) => {
          e.preventDefault()
          if (
            await submit('context', {
              context: { ...value, skills: value.skills?.map((s) => s.trim()).filter(Boolean) }
            })
          )
            close()
        }}
      >
        <label>
          Application name
          <input required value={value.name} onChange={(e) => set({ ...value, name: e.target.value })} />
        </label>
        <label>
          GitHub login
          <input
            disabled={!!initial.account}
            value={value.account}
            onChange={(e) => set({ ...value, account: e.target.value })}
          />
        </label>
        <label>
          Application knowledge
          <textarea
            value={value.knowledge}
            rows={4}
            maxLength={12000}
            placeholder="Business rules, shared contracts, scheduled jobs…"
            onChange={(e) => set({ ...value, knowledge: e.target.value })}
          />
        </label>
        <Authority value={value} set={set} />
        <h3>Linked repositories</h3>
        <button type="button" onClick={() => browse(!browsing)}>
          {browsing ? 'Close selector' : 'Browse GitHub repositories'}
        </button>
        {browsing && (
          <RepositoryPicker
            account={value.account}
            values={links.map((l) => l.repository).filter(Boolean)}
            change={(names, login) =>
              set({
                ...value,
                account: value.account || login || '',
                repositories: names.map(
                  (name) =>
                    links.find((l) => l.repository === name) || {
                      repository: name,
                      role: 'Service',
                      folder: ''
                    }
                )
              })
            }
          />
        )}
        {links.map((l, i) => (
          <fieldset key={i}>
            {(['repository', 'role', 'folder'] as const).map((k) => (
              <label key={k}>
                {k === 'repository'
                  ? 'Owner/repository'
                  : k === 'role'
                    ? 'Role'
                    : 'Allowed folder (optional)'}
                <input
                  required={k !== 'folder'}
                  value={l[k]}
                  onChange={(e) =>
                    set({
                      ...value,
                      repositories: links.map((v, j) => (i === j ? { ...l, [k]: e.target.value } : v))
                    })
                  }
                />
              </label>
            ))}
            <button
              type="button"
              onClick={() => set({ ...value, repositories: links.filter((_, j) => i !== j) })}
            >
              Remove link
            </button>
          </fieldset>
        ))}
        <button
          type="button"
          onClick={() =>
            set({ ...value, repositories: [...links, { repository: '', role: 'Service', folder: '' }] })
          }
        >
          Link repository
        </button>
        <label>
          Preferred skills
          <input
            list="available-skills"
            value={(value.skills || []).join(',')}
            placeholder="Comma-separated names"
            onChange={(e) => set({ ...value, skills: e.target.value.split(',') })}
          />
        </label>
        <datalist id="available-skills">
          {skills.map((s) => (
            <option key={s}>{s}</option>
          ))}
        </datalist>
        <label className="check">
          <input
            type="checkbox"
            checked={value.paused}
            onChange={(e) => set({ ...value, paused: e.target.checked })}
          />
          Pause new dispatches
        </label>
        <label className="check">
          <input
            type="checkbox"
            checked={value.autoReview}
            onChange={(e) => set({ ...value, autoReview: e.target.checked })}
          />
          Run a paid independent review in Delegated mode
        </label>
        <label className="check">
          <input
            type="checkbox"
            checked={!!value.reuseAnswers}
            onChange={(e) => set({ ...value, reuseAnswers: e.target.checked })}
          />
          Reuse the most recent human decision for identical questions in Delegated mode
        </label>
        <p className="small">
          Changing knowledge, skills or links invalidates existing drafts and approvals. Saved account
          bindings cannot be switched.
        </p>
        {error && <p role="alert">{error}</p>}
        <button className="primary">Save settings</button>
      </form>
    </Dialog>
  )
}
