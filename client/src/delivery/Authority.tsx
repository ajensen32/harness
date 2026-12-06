import type { Context, DecisionPolicy } from './api'

export const defaultPolicy: DecisionPolicy = {
  technical: true,
  business: false,
  externalReads: true,
  externalWrites: false,
  database: 'Off',
  delivery: 'Plans',
  security: false,
  maxTasks: 3,
  maxCalls: 12
}

export function Authority({ value, set }: { value: Context; set: (v: Context) => void }) {
  const policy = value.policy ?? defaultPolicy
  const change = (fields: Partial<DecisionPolicy>) => set({ ...value, policy: { ...policy, ...fields } })
  const rights = {
    technical: 'Technical choices and plan revisions',
    business: 'Product behavior and business rules',
    security: 'Security and access decisions',
    externalReads: 'Read from external services',
    externalWrites: 'Decisions about writes to external services'
  }
  const date = policy.expiresAt ? new Date(policy.expiresAt) : null
  return (
    <fieldset className="authority">
      <legend>Developer proxy</legend>
      <p className="small">
        Autonomy is {value.autonomy === 'Delegated' ? 'on' : 'off'}. Unanswered decisions stay in your inbox.
        These limits never grant credentials or bypass repository checks.
      </p>
      {value.autonomy !== 'Delegated' && (
        <label className="check">
          <input
            type="checkbox"
            checked={value.autonomy === 'Shadow'}
            onChange={(e) => set({ ...value, autonomy: e.target.checked ? 'Shadow' : 'Supervised', policy })}
          />
          Compare recommendations without acting
        </label>
      )}
      {Object.entries(rights).map(([key, label]) => (
        <label className="check" key={key}>
          <input
            type="checkbox"
            checked={Boolean(policy[key as keyof DecisionPolicy])}
            onChange={(e) => change({ [key]: e.target.checked })}
          />
          {label}
        </label>
      ))}
      <label>
        Database decisions
        <select value={policy.database} onChange={(e) => change({ database: e.target.value })}>
          {['Off', 'Read', 'Write', 'Schema', 'Destructive'].map((v) => (
            <option key={v}>{v}</option>
          ))}
        </select>
      </label>
      <label>
        Delivery limit
        <select value={policy.delivery} onChange={(e) => change({ delivery: e.target.value })}>
          <option value="Plans">Recommend plans only</option>
          <option value="Draft">Create draft pull requests</option>
          <option value="Merge">Merge verified changes</option>
          <option value="Deploy" disabled>
            Deploy · environment required
          </option>
        </select>
      </label>
      <div className="limits">
        <label>
          Tasks per request
          <input
            type="number"
            required
            min={1}
            max={50}
            value={policy.maxTasks}
            onChange={(e) => change({ maxTasks: Number(e.target.value) })}
          />
        </label>
        <label>
          Agent calls per request
          <input
            type="number"
            required
            min={1}
            max={100}
            value={policy.maxCalls}
            onChange={(e) => change({ maxCalls: Number(e.target.value) })}
          />
        </label>
      </div>
      <label>
        Authority expires (local time)
        <input
          type="datetime-local"
          value={
            date ? new Date(date.getTime() - date.getTimezoneOffset() * 60000).toISOString().slice(0, 16) : ''
          }
          onChange={(e) =>
            change({ expiresAt: e.target.value ? new Date(e.target.value).toISOString() : undefined })
          }
        />
      </label>
    </fieldset>
  )
}
