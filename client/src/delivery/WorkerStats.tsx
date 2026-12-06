import type { Item } from './api'

export function WorkerStats({ items }: { items: Item[] }) {
  const workers = [...new Set(items.filter(i => i.startedAt && i.target).map(i => i.target!))]
  if (!workers.length) return null
  return <section>
    <h3>Worker outcomes</h3>
    {workers.map(target => {
      const runs = items.filter(i => i.target === target && i.startedAt)
      const accepted = runs.filter(i => i.state === 'Accepted' && i.completedAt)
      const total = accepted.reduce((sum, i) => sum + Date.parse(i.completedAt!) - Date.parse(i.startedAt!), 0)
      return <article key={target}>
        <strong>{target}</strong>
        <p>{runs.length} started · {accepted.length} accepted · {runs.filter(i => i.state === 'Blocked').length} blocked · {runs.filter(i => i.state === 'Superseded').length} revised</p>
        {accepted.length > 0 && <span className="small">Average time to acceptance, including review · {Math.max(1, Math.round(total / accepted.length / 60000))} min</span>}
      </article>
    })}
  </section>
}
