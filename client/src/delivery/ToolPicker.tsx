import { useCallback, useEffect, useState } from 'react'
import { Check, RefreshCw, ShieldCheck, Wrench } from 'lucide-react'
import { api } from './api'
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
}
type Catalog = { account?: string; tools: Tool[]; notice?: string }
type Preferences = { enabledTools: string[]; autoAllowEligibleReads: boolean }

export type ToolSelection = { enabledTools: string[]; autoAllowEligibleReads: boolean }

export function ToolPicker({
  projectId,
  account,
  disabled = false,
  onChange
}: {
  projectId: string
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
  const [reads, setReads] = useState<Record<string, string[]>>({})
  const [test, setTest] = useState<Record<string, string>>({})

  const refresh = useCallback(async () => {
    if (!projectId || !account) {
      setCatalog({
        tools: [],
        notice: 'Choose the account assigned to this project to load its local tools.'
      })
      return
    }
    setTest({})
    setReads({})
    setLoading(true)
    setError('')
    try {
      const [next, prefs] = await Promise.all([
        api<Catalog>(
          'tools?projectId=' + encodeURIComponent(projectId) + '&account=' + encodeURIComponent(account)
        ),
        api<Preferences>(
          'tools/preferences?projectId=' +
            encodeURIComponent(projectId) +
            '&account=' +
            encodeURIComponent(account)
        )
      ])
      setCatalog(next)
      const resolved = {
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
  }, [projectId, account, onChange])

  useEffect(() => {
    void refresh()
  }, [refresh])

  async function save(next: ToolSelection) {
    setSaving(true)
    setError('')
    setTest((values) =>
      Object.fromEntries(Object.entries(values).filter(([id]) => next.enabledTools.includes(id)))
    )
    setSelection(next)
    onChange?.(next)
    try {
      await api('tools/preferences', { projectId, account, ...next })
    } catch (e) {
      setError((e as Error).message)
      void refresh()
    } finally {
      setSaving(false)
    }
  }

  async function check(tool: Tool) {
    setReads((v) => ({ ...v, [tool.id]: [] }))
    setTest((v) => ({ ...v, [tool.id]: 'Checking…' }))
    try {
      const result = await api<string>('tools/test', { projectId, account, toolId: tool.id })
      const names = result.split('Read-only tools: ')[1]?.split(', ').filter(Boolean) ?? []
      setReads((v) => ({ ...v, [tool.id]: names }))
      setTest((v) => ({ ...v, [tool.id]: result + ' · ' + new Date().toLocaleTimeString() }))
    } catch (e) {
      setTest((v) => ({ ...v, [tool.id]: (e as Error).message }))
    }
  }

  const visible = (catalog?.tools ?? []).filter((t) =>
    (t.name + ' ' + t.source + ' ' + t.group).toLowerCase().includes(search.trim().toLowerCase())
  )
  const groups = [...new Set(visible.map((tool) => tool.group))]
  return (
    <section className="tool-picker" aria-label="Copilot tools">
      <header className="tool-picker__heading">
        <h2>Project tools</h2>
        <button
          className="tool-picker__refresh"
          type="button"
          disabled={loading || disabled}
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
      {loading && <p role="status">Reading the local Copilot inventory…</p>}
      {catalog?.notice && (
        <p className="tool-picker__notice" role="status">
          {catalog.notice}
        </p>
      )}
      {error && (
        <p className="tool-picker__error" role="alert">
          {error}
        </p>
      )}
      {!catalog?.tools.length && !loading && (
        <p className="tool-picker__empty">No compatible tools are reported by this Copilot session.</p>
      )}
      <label className="tool-picker__policy">
        <input
          type="checkbox"
          checked={selection.autoAllowEligibleReads}
          disabled={disabled || saving || !account}
          onChange={(e) => void save({ ...selection, autoAllowEligibleReads: e.target.checked })}
        />
        <span>
          <strong>Automatically allow eligible reads</strong>
          <small>Read-only calls still obey project scope, account policy and provider restrictions.</small>
        </span>
        <ShieldCheck size={17} />
      </label>
      {catalog?.tools.length && !visible.length && !loading ? (
        <p role="status">No matching tools or servers.</p>
      ) : null}
      {groups.map((group) => (
        <fieldset key={group} className="tool-picker__group">
          <legend>{group}</legend>
          {visible
            .filter((tool) => tool.group === group)
            .map((tool) => {
              const checked = selection.enabledTools.includes(tool.id)
              return (
                <div className="tool-picker__item" key={tool.id}>
                  <label className="tool-picker__toggle">
                    <input
                      type="checkbox"
                      checked={checked}
                      disabled={disabled || saving || (!tool.eligible && !tool.id.startsWith('mcp:'))}
                      onChange={(e) => {
                        if (
                          e.target.checked &&
                          tool.id.startsWith('mcp:') &&
                          !confirm(
                            'Trust ' +
                              tool.name +
                              ' from ' +
                              tool.source +
                              ' for this project? Copilot can start its configured local program or connect to its service.'
                          )
                        )
                          return
                        const ids = e.target.checked
                          ? [...selection.enabledTools, tool.id]
                          : selection.enabledTools.filter((id) => id !== tool.id)
                        void save({ ...selection, enabledTools: ids })
                      }}
                    />
                    <span>
                      <Wrench size={15} />
                      <strong>{tool.name}</strong>
                      <small>
                        {tool.source} ·{' '}
                        {checked && test[tool.id]?.startsWith('Connected')
                          ? 'Connection tested'
                          : tool.status}
                      </small>
                    </span>
                  </label>
                  <span className={'tool-picker__state' + (tool.authenticated ? ' is-ready' : '')}>
                    {tool.group === 'Copilot'
                      ? 'Built in'
                      : checked && test[tool.id]?.startsWith('Connected')
                        ? 'Connected'
                        : checked
                          ? 'Enabled'
                          : 'Not started'}
                  </span>
                  <button
                    type="button"
                    className="tool-picker__test"
                    disabled={disabled || saving || (!checked && tool.id.startsWith('mcp:'))}
                    onClick={() => void check(tool)}
                  >
                    Test
                  </button>
                  {checked &&
                    reads[tool.id]?.map((name) => {
                      const key = 'off:' + tool.name + '/' + name
                      return (
                        <label className="tool-picker__reason check" key={key}>
                          <input
                            type="checkbox"
                            disabled={saving || disabled}
                            checked={!selection.enabledTools.includes(key)}
                            onChange={(e) =>
                              void save({
                                ...selection,
                                enabledTools: e.target.checked
                                  ? selection.enabledTools.filter((x) => x !== key)
                                  : [...selection.enabledTools, key]
                              })
                            }
                          />
                          {name}
                        </label>
                      )
                    })}
                  {tool.reason && (
                    <p className="tool-picker__reason">
                      {tool.reason}{' '}
                      {tool.id.startsWith('mcp:') && (
                        <a
                          href="https://code.visualstudio.com/docs/agents/reference/mcp-configuration"
                          target="_blank"
                          rel="noreferrer"
                        >
                          Open setup
                        </a>
                      )}
                    </p>
                  )}
                  {test[tool.id] && (
                    <p className="tool-picker__result" role="status">
                      {test[tool.id]}
                    </p>
                  )}
                </div>
              )
            })}
        </fieldset>
      ))}
      {saving && (
        <span className="tool-picker__saved" role="status">
          <Check size={14} /> Saving choices…
        </span>
      )}
    </section>
  )
}
