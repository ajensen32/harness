import { ImproverInbox } from '../agents/ImproverInbox'
import { Overview, type Summary } from './Overview'
import { PendingDecisions } from './PendingDecisions'

const filters = ['Needs you', 'Deferred', 'Handled', 'Improvements']
export function InboxView({ projects, filter }: { projects: Summary[]; filter?: string }) {
  const findings = projects.reduce((total, p) => total + (p.findings ?? 0) + p.improvements, 0)
  const current =
    filters.find((x) => x === filter) ??
    (filter && /^[\da-f-]{36}$/i.test(filter) ? 'Improvements' : 'Needs you')
  const relevant = projects.filter(
    (p) => current === 'Handled' || p.questions || (current === 'Needs you' && p.interruptions?.length)
  )
  return (
    <>
      <nav className="filters" aria-label="Inbox filters">
        {filters.map((f, i) => (
          <a key={f} href={i ? '#Inbox/' + f : '#Inbox'} aria-current={current === f ? 'page' : undefined}>
            {f}
            {f === 'Improvements' && findings > 0 && <span className="count">{findings}</span>}
          </a>
        ))}
      </nav>
      {current === 'Improvements' ? (
        <>
          <ImproverInbox />
          <Overview page="Improvements" projects={projects} />
        </>
      ) : (
        <>
          <section className="panel decisions-list">
            <h2>{current === 'Needs you' ? 'Questions and interruptions' : current + ' decisions'}</h2>
            {relevant.map((p) => (
              <PendingDecisions key={p.id} project={p} filter={current} />
            ))}
            <p className="empty-questions">
              No{' '}
              {current === 'Needs you'
                ? 'open questions or interruptions'
                : current.toLowerCase() + ' decisions'}
              .
            </p>
          </section>
          {current === 'Needs you' && <Overview page="Inbox" projects={projects} />}
        </>
      )}
    </>
  )
}
