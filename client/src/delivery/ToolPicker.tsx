import { useState } from 'react'
import { Check, RefreshCw, ShieldCheck } from 'lucide-react'
import { Dialog } from '../Dialog'
import { api, type Inventory } from './api'
import { useToolCatalog, type Server, type Tool, type ToolSelection } from './useToolCatalog'
import './ToolPicker.css'

export function ToolPicker({
  projectId,
  account,
  disabled = false,
  skills = []
}: {
  projectId: string
  account: string
  disabled?: boolean
  skills?: Inventory['skillCards']
}) {
  const { catalog, selection, setSelection, test, check, forget, refresh, loading, error, setError } =
    useToolCatalog(projectId, account)
  const [search, find] = useState('')
  const [saving, setSaving] = useState(false)
  const [trust, promptTrust] = useState<Tool>()
  const [editor, edit] = useState<Server>()
  const [original, setOriginal] = useState('')
  const locked = saving || disabled || loading || !account || !!catalog?.notice || !catalog
  async function save(value: ToolSelection) {
    setSaving(true)
    setError('')
    const inherited =
      !!selection.inherited &&
      selection.autoAllowEligibleReads === value.autoAllowEligibleReads &&
      selection.enabledTools.filter((id) => id.startsWith('tool:')).join() ===
        value.enabledTools.filter((id) => id.startsWith('tool:')).join()
    const next = { ...value, inherited }
    try {
      await api('tools/preferences', { ...next, projectId, account })
      setSelection(next)
      window.dispatchEvent(new Event('tool-preferences'))
      if (next.servers !== selection.servers) await refresh()
      edit(undefined)
    } catch (e) {
      setError((e as Error).message)
    } finally {
      setSaving(false)
    }
  }
  function toggle(id: string) {
    const ids = selection.enabledTools
    if (id.startsWith('mcp:')) forget(id)
    void save({ ...selection, enabledTools: ids.includes(id) ? ids.filter((k) => k !== id) : [...ids, id] })
  }
  function changeServer(value?: Server) {
    const servers = (selection.servers || []).filter((s) => s.name !== original)
    if (value) servers.push(value)
    for (const key of [original, value?.name]) forget('mcp:' + key)
    void save({
      ...selection,
      servers,
      enabledTools: selection.enabledTools.filter(
        (id) => id !== 'mcp:' + original && id !== 'mcp:' + value?.name
      )
    })
  }
  const matches = (value: string) => value.toLowerCase().includes(search.trim().toLowerCase())
  const visible = (catalog?.tools || []).filter(
    (t) =>
      (t.eligible || t.id.startsWith('mcp:')) && matches([t.name, t.source, t.group, t.description].join(' '))
  )
  const availableSkills = skills.filter((s) => s.enabled && matches(s.name + ' ' + s.description))
  const groups = [...new Set(visible.map((t) => t.group))]
  return (
    <section className="tool-picker" aria-label="Copilot tools">
      <header className="tool-picker__heading">
        <button
          type="button"
          className="tool-picker__refresh"
          disabled={loading || saving || disabled}
          onClick={() => void refresh()}
        >
          <RefreshCw size={16} />
          Refresh
        </button>
      </header>
      <input
        type="search"
        aria-label="Search tools"
        placeholder="Search tools, skills or servers"
        value={search}
        onChange={(e) => find(e.target.value)}
      />
      <small>
        Copilot’s built-in reads are on by default. Changes apply from the next message in this project.
      </small>
      {!account && <p role="status">Sign in to Copilot to choose tools.</p>}
      {loading && <p role="status">Reading local inventory…</p>}
      {catalog?.notice && <p role="status">{catalog.notice}</p>}
      {error && (
        <p className="tool-picker__error" role="alert">
          {error}
        </p>
      )}
      <label className="tool-picker__policy">
        <input
          type="checkbox"
          checked={selection.autoAllowEligibleReads}
          disabled={locked || !account}
          onChange={(e) => void save({ ...selection, autoAllowEligibleReads: e.target.checked })}
        />
        <span>
          <strong>Automatically allow eligible reads</strong>
          <small>Project scope and provider restrictions still apply.</small>
        </span>
        <ShieldCheck size={17} />
      </label>
      {!search && (
        <div className="inventory-actions">
          <small>Checks are snapshots. Edit imported servers in their source profile.</small>
          <button
            disabled={locked}
            onClick={() => {
              setOriginal('')
              edit({ name: '', url: '' })
            }}
          >
            Add server
          </button>
        </div>
      )}
      {!visible.length && !availableSkills.length && !loading && (
        <p role="status">No matching tools or servers.</p>
      )}
      {groups.map((group) => (
        <fieldset className="tool-picker__group" key={group}>
          <legend>{group}</legend>
          {visible
            .filter((t) => t.group === group)
            .map((t) => {
              const mcp = t.id.startsWith('mcp:')
              const enabled = selection.enabledTools.includes(t.id)
              const server = selection.servers?.find((s) => s.name === t.name)
              const result = enabled ? test[t.id] : undefined
              const checking = result?.status.endsWith('…')
              return (
                <div className="tool-picker__item" key={t.id}>
                  <label className="tool-picker__toggle">
                    <input
                      type="checkbox"
                      checked={enabled}
                      disabled={locked || checking || (!enabled && t.status === 'Configuration error')}
                      onChange={() => (mcp && !enabled ? promptTrust(t) : toggle(t.id))}
                    />
                    <span>
                      <strong title={t.description}>{t.name}</strong>
                      <small>{[t.source, t.transport, t.endpoint].filter(Boolean).join(' · ')}</small>
                    </span>
                  </label>
                  <span className="tool-picker__state">
                    {mcp ? result?.status || t.status : enabled ? 'Enabled' : 'Off'}
                  </span>
                  {mcp && (
                    <button
                      className="tool-picker__test"
                      disabled={locked || checking || !enabled}
                      onClick={() => void check(t.id)}
                    >
                      Test
                    </button>
                  )}
                  {t.reason && <small className="tool-picker__reason">{t.reason}</small>}
                  {mcp && (
                    <div className="tool-picker__result" role="status">
                      {result && (
                        <p>{[result.authentication, result.detail, result.at].filter(Boolean).join(' · ')}</p>
                      )}
                      {t.transport === 'Remote' && enabled && (
                        <button disabled={locked || checking} onClick={() => void check(t.id, true)}>
                          Sign in again
                        </button>
                      )}
                      {server && (
                        <button
                          disabled={locked || checking}
                          onClick={() => {
                            setOriginal(server.name)
                            edit(server)
                          }}
                        >
                          Manage server
                        </button>
                      )}
                      {!!result?.tools?.length && (
                        <details>
                          <summary>Exposed tools · {result.tools.length}</summary>
                          {result.tools.map((r) => {
                            const id = 'off:' + t.name + '/' + r.name
                            return (
                              <label key={id} className="tool-picker__toggle">
                                <input
                                  type="checkbox"
                                  disabled={locked || !r.readOnly}
                                  checked={r.readOnly && !selection.enabledTools.includes(id)}
                                  onChange={() => toggle(id)}
                                />
                                <span>
                                  <strong>{r.name}</strong>
                                  <small>{r.readOnly ? r.description : 'Read-only access unavailable'}</small>
                                </span>
                              </label>
                            )
                          })}
                        </details>
                      )}
                    </div>
                  )}
                </div>
              )
            })}
        </fieldset>
      ))}
      {availableSkills.length > 0 && (
        <fieldset className="tool-picker__group">
          <legend>Skills</legend>
          {availableSkills.map((s) => {
            const id = 'disable-skill:' + s.name
            return (
              <label key={s.path || s.name} className="tool-picker__toggle skill-toggle">
                <input
                  type="checkbox"
                  checked={!selection.enabledTools.includes(id)}
                  disabled={locked}
                  onChange={() => toggle(id)}
                />
                <span>
                  <strong title={s.description}>{s.name}</strong>
                </span>
              </label>
            )
          })}
        </fieldset>
      )}
      {saving && (
        <span role="status">
          <Check size={14} /> Saving choices…
        </span>
      )}
      {trust && (
        <Dialog title={'Trust ' + trust.name + '?'} close={() => promptTrust(undefined)}>
          <p>
            {trust.source} · {trust.endpoint}
          </p>
          <p>
            Copilot can start the configured program or contact its service for this project. Only enable
            sources you recognize.
          </p>
          <div className="row">
            <button onClick={() => promptTrust(undefined)}>Cancel</button>
            <button
              className="primary"
              onClick={() => {
                toggle(trust.id)
                promptTrust(undefined)
              }}
            >
              Trust for this project
            </button>
          </div>
        </Dialog>
      )}
      {editor && (
        <Dialog title={original ? 'Manage server' : 'Add HTTPS server'} close={() => edit(undefined)}>
          <label>
            Name
            <input value={editor.name} onChange={(e) => edit({ ...editor, name: e.target.value })} />
          </label>
          <label>
            Endpoint without credentials
            <input type="url" value={editor.url} onChange={(e) => edit({ ...editor, url: e.target.value })} />
          </label>
          <p>Saving clears trust. Only this project's Harness configuration changes.</p>
          {error && <p role="alert">{error}</p>}
          <div className="row">
            {original && (
              <button disabled={saving} onClick={() => changeServer()}>
                Remove server
              </button>
            )}
            <button
              className="primary"
              disabled={
                locked ||
                !editor.name.trim() ||
                !editor.url ||
                catalog?.tools.some(
                  (t) =>
                    t.id.startsWith('mcp:') &&
                    t.name !== original &&
                    t.name.toLowerCase() === editor.name.toLowerCase()
                )
              }
              onClick={() => changeServer(editor)}
            >
              Save server
            </button>
          </div>
        </Dialog>
      )}
    </section>
  )
}
