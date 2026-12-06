import { useState, type ReactNode } from 'react'
import { Search } from 'lucide-react'
import { Dialog } from '../Dialog'
import { Markdown } from '../delivery/Markdown'
import type { Inventory } from '../delivery/api'
import { useToolCatalog } from '../delivery/useToolCatalog'
import './inventory.css'

type Skill = NonNullable<Inventory['skillCards']>[number]
type Row = {
  id: string
  name: string
  summary?: string
  status: string
  tone?: 'available' | 'attention'
  extra?: string
  action?: ReactNode
}
const short = (value?: string) => {
  const text = value?.replace(/\s+/g, ' ').trim()
  return text && text.length > 160 ? text.slice(0, 157) + '…' : text
}
const sections = ['Connections', 'Tools', 'Skills', 'Models'] as const
type Section = (typeof sections)[number]

export function InventoryView({
  data,
  projectId,
  account
}: {
  data: Inventory
  projectId: string
  account: string
}) {
  const [section, show] = useState<Section>('Connections')
  const [query, filter] = useState('')
  const [preview, open] = useState<Skill>()
  const { catalog, selection, test, check, loading, error } = useToolCatalog(projectId, account)
  const tools = catalog?.tools ?? []
  const enabled = (id: string) => selection.enabledTools.includes(id)
  const trusted =
    !!data.copilot && !!data.login && data.login.toLowerCase() === account.toLowerCase() && !catalog?.notice
  const connections: Row[] = tools
    .filter((t) => t.id.startsWith('mcp:'))
    .map((t) => {
      const invalid = t.status === 'Configuration error'
      const active = enabled(t.id)
      const result = active && !invalid ? test[t.id] : undefined
      const busy = result?.status.endsWith('…')
      const status = result?.status || t.status
      const canCheck = trusted && active && !invalid
      return {
        id: t.id,
        name: t.name,
        status,
        tone:
          status === 'Test passed'
            ? 'available'
            : invalid ||
                ['Check failed', 'Sign-in required', 'Unavailable', 'Timed out', 'Sign-in blocked'].includes(
                  status
                )
              ? 'attention'
              : undefined,
        summary: [t.source, t.transport, t.endpoint].filter(Boolean).join(' · '),
        extra: result
          ? [
              result.authentication === status ? undefined : result.authentication,
              result.detail,
              result.tools?.length ? result.tools.length + ' tools' : '',
              result.at
            ]
              .filter(Boolean)
              .join(' · ')
          : t.reason || (!active ? 'Off in chat' : undefined),
        action: canCheck && (
          <>
            <button disabled={busy} onClick={() => void check(t.id)} aria-label={'Test ' + t.name}>
              Test
            </button>
            {t.transport === 'Remote' && (
              <button disabled={busy} onClick={() => void check(t.id, true)}>
                Sign in again
              </button>
            )}
          </>
        )
      }
    })
  const builtins: Row[] = tools
    .filter((t) => !t.id.startsWith('mcp:'))
    .map((t) => ({
      id: t.id,
      name: t.name,
      summary: short(t.description) || t.source,
      status: !t.eligible ? 'Workflow managed' : enabled(t.id) ? 'Available in chat' : 'Off in chat',
      tone: t.eligible && enabled(t.id) ? 'available' : undefined,
      extra: t.reason
    }))
  // The runtime inventory is also available before the user has added a project.
  for (const raw of data.servers ?? []) {
    const [name, ...details] = raw.split(' · ')
    if (!connections.some((row) => row.name.toLowerCase() === name.toLowerCase()))
      connections.push({
        id: raw,
        name,
        summary: 'Copilot runtime',
        status: details.join(' · ') || 'Discovered'
      })
  }
  for (const name of data.tools ?? []) {
    if (!builtins.some((row) => row.name === name))
      builtins.push({ id: name, name, status: 'Imported', summary: 'Copilot runtime' })
  }
  const skills: Row[] = data.skillCards?.length
    ? data.skillCards.map((skill) => {
        const disabled = !skill.enabled || enabled('disable-skill:' + skill.name)
        return {
          id: skill.path || skill.name,
          name: skill.name,
          summary: short(skill.description) || skill.source,
          status: !skill.enabled ? 'Disabled by Copilot' : disabled ? 'Off in chat' : 'Available',
          tone: disabled ? undefined : 'available',
          action: skill.content && (
            <button onClick={() => open(skill)} aria-label={'View ' + skill.name}>
              View
            </button>
          )
        }
      })
    : (data.skills ?? []).map((name) => ({ id: name, name, status: 'Discovered' }))
  const models: Row[] = [...(data.catalog?.length ? data.catalog : (data.models ?? []))]
    .sort((a, b) => Number(!!a.restriction) - Number(!!b.restriction))
    .map((m) => ({
      id: m.id,
      name: m.name,
      status: m.restriction || 'Available',
      tone: m.restriction ? undefined : 'available',
      summary: [
        m.vendor,
        m.id,
        m.vision ? 'Vision' : null,
        m.efforts?.length ? 'Effort ' + m.efforts.join(', ') : null,
        m.rate != null ? m.rate + '×' : null
      ]
        .filter(Boolean)
        .join(' · ')
    }))
  const rows = { Connections: connections, Tools: builtins, Skills: skills, Models: models }
  const hints = {
    Connections: 'Test a trusted server to check access. Use the wrench in Discussion to enable a server.',
    Tools: 'Copilot provides these tools. Use the wrench in Discussion to change which tools chat can use.',
    Skills: 'Skills provide instructions for specific tasks. Open a skill to read its instructions.',
    Models:
      'These models were reported by Copilot. Choose a model in Discussion. GitHub checks cloud access separately.'
  }
  const visible = rows[section].filter((r) =>
    [r.name, r.summary, r.extra, r.status].join(' ').toLowerCase().includes(query.trim().toLowerCase())
  )
  const checking = loading && (section === 'Connections' || section === 'Tools')
  return (
    <div className="inventory">
      <div role="group" className="inventory-tabs" aria-label="Inventory categories">
        {sections.map((key) => (
          <button
            key={key}
            aria-pressed={section === key}
            onClick={() => {
              show(key)
              filter('')
            }}
          >
            {key}
            <span aria-hidden="true">{rows[key].length}</span>
          </button>
        ))}
      </div>
      <div className="inventory-filter">
        <p>{hints[section]}</p>
        <label>
          <Search size={15} />
          <input
            type="search"
            aria-label={'Search ' + section.toLowerCase()}
            placeholder={'Search ' + section.toLowerCase()}
            value={query}
            onChange={(e) => filter(e.target.value)}
          />
        </label>
      </div>
      {error && <p role="alert">{error}</p>}
      {catalog?.notice && <p role="status">{catalog.notice}</p>}
      {checking ? (
        <p role="status">Checking project inventory…</p>
      ) : visible.length ? (
        <ul aria-label={section}>
          {visible.map((row) => (
            <li key={row.id}>
              <div className="inventory-info">
                <strong>{row.name}</strong>
                {row.summary && <span>{row.summary}</span>}
                {row.extra && <span>{row.extra}</span>}
              </div>
              <span className="inventory-status" role="status" data-tone={row.tone}>
                {row.status}
              </span>
              {row.action && <div className="inventory-controls">{row.action}</div>}
            </li>
          ))}
        </ul>
      ) : (
        <p role="status">
          {query.trim() ? 'No matches found.' : 'No ' + section.toLowerCase() + ' reported.'}
        </p>
      )}
      {section === 'Skills' && !!data.plugins?.length && !query && (
        <p className="small">Plugins · {data.plugins.join(', ')}</p>
      )}
      {preview && (
        <Dialog title={preview.name} close={() => open(undefined)}>
          <p className="small">
            {preview.source} · {preview.path}
          </p>
          <Markdown text={preview.content || ''} />
        </Dialog>
      )}
    </div>
  )
}
