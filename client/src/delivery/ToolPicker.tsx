import { useCallback, useEffect, useState } from 'react'
import { Check, RefreshCw, ShieldCheck } from 'lucide-react'
import { Dialog } from '../Dialog'
import { InventoryView } from '../runtime/InventoryView'
import { api, type Inventory } from './api'
import './ToolPicker.css'

type Tool = {
  id: string
  name: string
  group: string
  source: string
  status: string
  authenticated: boolean
  eligible: boolean
  enabled: boolean
  reason?: string
  description?: string
  parameters?: string
  endpoint?: string
  transport?: string
}
type Catalog = { account?: string; tools: Tool[]; notice?: string; usage?: Record<string, string> }
type Server = { name: string; url: string }
type Test = {
  status: string
  authentication?: string
  detail?: string
  at?: string
  tools?: { name: string; description?: string; readOnly: boolean }[]
}
export type ToolSelection = {
  enabledTools: string[]
  autoAllowEligibleReads: boolean
  servers?: Server[]
  inherited?: boolean
  preferredModel?: string
  reviewModel?: string
}
const lastChecks = new Map<string, Test>()

export function ToolPicker({
  inventory,
  projectName,
  projectId,
  account,
  disabled = false,
  onChange
}: {
  projectId: string
  inventory?: Inventory
  projectName?: string
  account: string
  disabled?: boolean
  onChange?: (selection: ToolSelection) => void
}) {
  const [search, find] = useState('')
  const [catalog, setCatalog] = useState<Catalog>()
  const [selection, setSelection] = useState<ToolSelection>({
    enabledTools: [],
    autoAllowEligibleReads: true
  })
  const [loading, setLoading] = useState(false)
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState('')
  const [section, select] = useState('Connections')
  const [trust, promptTrust] = useState<Tool>()
  const [editor, edit] = useState<Server>()
  const [original, setOriginal] = useState('')
  const [test, setTest] = useState<Record<string, Test>>({})
  const cacheKey = account + '/' + projectId + '/'
  const locked = saving || disabled || loading || !account || !!catalog?.notice
  const refresh = useCallback(async () => {
    if (!projectId || !account) {
      setCatalog({
        tools: [],
        notice: 'Choose the account assigned to this project to load its local tools.'
      })
      return
    }

    setLoading(true)
    setError('')
    try {
      const [next, prefs] = await Promise.all([
        api<Catalog>(
          'tools?projectId=' + encodeURIComponent(projectId) + '&account=' + encodeURIComponent(account)
        ),
        api<ToolSelection>(
          'tools/preferences?projectId=' +
            encodeURIComponent(projectId) +
            '&account=' +
            encodeURIComponent(account)
        )
      ])
      setCatalog(next)
      setTest(
        Object.fromEntries(
          next.tools
            .filter((t) => lastChecks.has(cacheKey + t.id))
            .map((t) => [t.id, lastChecks.get(cacheKey + t.id)!])
        )
      )
      const resolved = {
        ...prefs,
        enabledTools: prefs.enabledTools ?? [],
        autoAllowEligibleReads: prefs.autoAllowEligibleReads ?? true
      }
      setSelection(resolved)
      onChange?.(resolved)
    } catch (e) {
      setError((e as Error).message)
    } finally {
      setLoading(false)
    }
  }, [projectId, account, onChange, cacheKey])

  useEffect(() => {
    void refresh()
  }, [refresh])

  async function save(value: ToolSelection, mode: 'local' | 'inherit' | 'defaults' = 'local') {
    setSaving(true)
    setError('')
    const inherits =
      mode !== 'local' ||
      (!!selection.inherited &&
        selection.preferredModel === value.preferredModel &&
        selection.reviewModel === value.reviewModel &&
        selection.autoAllowEligibleReads === value.autoAllowEligibleReads &&
        selection.enabledTools.filter((id) => id.startsWith('tool:')).join() ===
          value.enabledTools.filter((id) => id.startsWith('tool:')).join())
    const next = { ...value, inherited: inherits }
    try {
      await api('tools/preferences', { ...next, projectId, account, setDefaults: mode === 'defaults' })
      setSelection(next)
      onChange?.(next)
      window.dispatchEvent(new Event('tool-preferences'))
      if (mode !== 'local' || next.servers !== selection.servers) await refresh()
      edit(undefined)
    } catch (e) {
      setError((e as Error).message)
    } finally {
      setSaving(false)
    }
  }
  function toggle(id: string) {
    const ids = selection.enabledTools
    lastChecks.delete(cacheKey + id)
    setTest((v) => ({ ...v, [id]: { status: 'Not checked' } }))
    void save({ ...selection, enabledTools: ids.includes(id) ? ids.filter((k) => k !== id) : [...ids, id] })
  }
  async function check(id: string, login = false) {
    setTest((v) => ({ ...v, [id]: { status: login ? 'Waiting for sign-in…' : 'Checking…' } }))
    let result: Test
    try {
      result = await api<Test>('tools/test', { projectId, account, toolId: id, login })
    } catch (e) {
      result = { status: 'Check failed', detail: (e as Error).message }
    }
    result.at = new Date().toLocaleString()
    lastChecks.set(cacheKey + id, result)
    setTest((v) => ({ ...v, [id]: result }))
  }
  function changeServer(value?: Server) {
    const servers = (selection.servers || []).filter((s) => s.name !== original)
    if (value) servers.push(value)
    for (const key of [original, value?.name]) lastChecks.delete(cacheKey + 'mcp:' + key)
    void save({
      ...selection,
      servers,
      enabledTools: selection.enabledTools.filter(
        (id) => id !== 'mcp:' + original && id !== 'mcp:' + value?.name
      )
    })
  }
  const list = section === 'Connections' || section === 'Tools'
  const visible = (catalog?.tools || []).filter(
    (t) =>
      (!inventory || t.id.startsWith('mcp:') === (section === 'Connections')) &&
      [t.name, t.source, t.group, t.description].join(' ').toLowerCase().includes(search.trim().toLowerCase())
  )
  const groups = [...new Set(visible.map((t) => t.group))]
  return (
    <section className="tool-picker" aria-label="Copilot tools">
      {inventory && (
        <>
          <div className="inventory-tabs">
            {['Connections', 'Tools', 'Skills', 'Models'].map((key) => (
              <button
                key={key}
                aria-pressed={section === key}
                onClick={() => {
                  select(key)
                  find('')
                }}
              >
                {key}
              </button>
            ))}
          </div>
          <div className="inventory-actions">
            <small>
              {selection.inherited ? 'Account defaults' : 'Project overrides'} · {projectName}
            </small>
            <button disabled={locked} onClick={() => void save(selection, 'defaults')}>
              Use tools and models as defaults
            </button>
            {!selection.inherited && (
              <button disabled={locked} onClick={() => void save(selection, 'inherit')}>
                Restore defaults
              </button>
            )}
          </div>
          <small>
            Built-in tools and model choices can follow this account. Server trust and skill exclusions stay
            with this project.
          </small>
        </>
      )}
      {list && (
        <>
          <header className="tool-picker__heading">
            <h2>{section === 'Connections' ? 'MCP servers' : 'Copilot tools'}</h2>
            <button
              className="tool-picker__refresh"
              disabled={saving || disabled || loading}
              onClick={() => void refresh()}
            >
              <RefreshCw size={16} /> Refresh
            </button>
          </header>
          <input
            type="search"
            aria-label="Search tools"
            placeholder="Search tools or servers"
            value={search}
            onChange={(e) => find(e.target.value)}
          />
        </>
      )}
      {loading && <p role="status">Reading local inventory…</p>}
      {catalog?.notice && <p role="status">{catalog.notice}</p>}
      {error && (
        <p className="tool-picker__error" role="alert">
          {error}
        </p>
      )}
      {inventory && !list ? (
        <InventoryView
          key={section}
          data={inventory}
          section={section}
          selection={selection}
          save={save}
          locked={locked}
          usage={catalog?.usage}
        />
      ) : (
        <>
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
          {inventory && section === 'Connections' && (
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
          {!visible.length && !loading && <p role="status">No matching tools or servers.</p>}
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
                  const used = catalog?.usage?.[t.id]
                  if (!mcp && !t.eligible)
                    return (
                      <details key={t.id} className="inventory-line">
                        <summary>{t.name} · Managed by workflow</summary>
                        <strong>{t.reason}</strong>
                        <p>{t.description}</p>
                      </details>
                    )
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
                      {!mcp && (
                        <details className="tool-picker__reason">
                          <summary>About this tool</summary>
                          <p>{t.description}</p>
                          <small>
                            {used
                              ? 'Last used ' + new Date(used).toLocaleString()
                              : 'No usage recorded in this project'}
                          </small>
                          {t.parameters && <pre>{t.parameters}</pre>}
                        </details>
                      )}
                      {mcp && (
                        <div className="tool-picker__result" role="status">
                          {result && (
                            <p>
                              {[result.authentication, result.detail, result.at].filter(Boolean).join(' · ')}
                            </p>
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
                                      <small>
                                        {r.readOnly ? r.description : 'Read-only access unavailable'}
                                      </small>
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
        </>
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
            Copilot can start the configured program or contact its service for{' '}
            {projectName || 'this project'}. Only enable sources you recognize.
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
