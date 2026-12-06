import { useState } from 'react'
import { Markdown } from '../delivery/Markdown'
import type { Inventory } from '../delivery/api'
import type { ToolSelection } from '../delivery/ToolPicker'

export function InventoryView({
  data,
  section,
  selection,
  save,
  locked,
  usage = {}
}: {
  data: Inventory
  section?: string
  selection?: ToolSelection
  save?: (value: ToolSelection) => void
  locked?: boolean
  usage?: Record<string, string>
}) {
  const [filter, search] = useState('')
  const skills: NonNullable<Inventory['skillCards']> = data.skillCards?.length
    ? data.skillCards
    : data.skills.map((name) => ({ name, description: '', enabled: true, source: 'Local' }))
  const models = data.catalog?.length ? data.catalog : data.models
  const matches = (value: string) => value.toLowerCase().includes(filter.trim().toLowerCase())
  return (
    <div className="inventory">
      <input
        type="search"
        aria-label="Search inventory"
        placeholder={'Search ' + (section?.toLowerCase() || 'inventory')}
        value={filter}
        onChange={(e) => search(e.target.value)}
      />
      {(!section || section === 'Skills') && (
        <>
          <h3>Skills · {skills.length}</h3>
          {skills
            .filter((s) => matches(s.name + ' ' + s.description + ' ' + s.source))
            .map((s, i) => {
              const key = 'disable-skill:' + s.name
              const disabled = selection?.enabledTools.includes(key)
              return (
                <details key={i}>
                  <summary>
                    {s.name}{' '}
                    <small>
                      {s.source} · {disabled || !s.enabled ? 'Disabled' : 'Available'}
                    </small>
                  </summary>
                  <p>{s.description}</p>
                  {s.path && <code>{s.path}</code>}
                  {selection && save && (
                    <label className="check">
                      <input
                        type="checkbox"
                        disabled={locked || !s.enabled}
                        checked={s.enabled && !disabled}
                        onChange={() =>
                          save({
                            ...selection,
                            enabledTools: disabled
                              ? selection.enabledTools.filter((k) => k !== key)
                              : [...selection.enabledTools, key]
                          })
                        }
                      />
                      Allow in local research
                    </label>
                  )}
                  <small>
                    {usage['skill:' + s.name]
                      ? 'Last invoked ' + new Date(usage['skill:' + s.name]).toLocaleString()
                      : 'No invocation recorded in this project'}
                  </small>
                  {s.content ? <Markdown text={s.content} /> : <p>Copilot did not supply a local preview.</p>}
                </details>
              )
            })}
          {!skills.length && <p>No skills discovered.</p>}
          <h3>Plugins · {data.plugins.length}</h3>
          {data.plugins.map((name) => (
            <p key={name}>{name}</p>
          ))}
        </>
      )}
      {(!section || section === 'Models') && (
        <>
          <h3>
            Available in Harness · {data.models.length} of {models.length} entries
          </h3>
          <p className="small">
            Copilot reports local availability. Cloud access is checked when work is submitted.
          </p>
          {selection && save && (
            <div className="model-prefs">
              {(['preferredModel', 'reviewModel'] as const).map((key) => (
                <label key={key}>
                  {key === 'preferredModel' ? 'Conversation and planning' : 'Independent review'}
                  <select
                    disabled={locked}
                    value={selection[key] || ''}
                    onChange={(e) => save({ ...selection, [key]: e.target.value })}
                  >
                    <option value="">
                      {key === 'preferredModel' ? 'Lowest cost supported default' : 'Use conversation model'}
                    </option>
                    {data.models.map((m) => (
                      <option key={m.id} value={m.id}>
                        {m.name}
                      </option>
                    ))}
                  </select>
                </label>
              ))}
            </div>
          )}
          {[...models]
            .sort((a, b) => Number(!!a.restriction) - Number(!!b.restriction))
            .filter((m) => matches(m.name + ' ' + m.id))
            .map((m) => (
              <details key={m.id}>
                <summary>
                  {m.name}{' '}
                  <small>
                    {m.restriction ||
                      [m.vendor, m.vision ? 'Vision' : null, m.rate != null ? m.rate + '×' : null]
                        .filter(Boolean)
                        .join(' · ') ||
                      'Available'}
                  </small>
                </summary>
                <code>{m.id}</code>
                <p>
                  {m.efforts?.length
                    ? 'Reasoning effort · ' + m.efforts.join(', ')
                    : 'No configurable reasoning effort reported.'}
                </p>
              </details>
            ))}
        </>
      )}
      {!section && (
        <>
          {[...data.tools, ...data.servers].filter(matches).map((name) => (
            <div className="inventory-line" key={name}>
              {name}
            </div>
          ))}
        </>
      )}
    </div>
  )
}
