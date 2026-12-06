import { ArrowUpRight, ChartNoAxesCombined, CircleCheck, CircleDot, Inbox, Timer } from 'lucide-react'
import type { Item } from '../delivery/api'

export type Summary = {
  id: string
  name: string
  account?: string
  pending?: string[]
  interruptions?: string[]
  findings?: number
  questions: number
  improvements: number
  accepted: number
  minutes: number
  recorded: number
  attempts: number
  tasks: Item[]
}
export const needs = (p: Summary) =>
  p.questions +
  (p.interruptions?.length ?? 0) +
  (p.findings ?? 0) +
  p.tasks.filter((t) => ['Draft', 'Review', 'Blocked'].includes(t.state)).length
export const running = (p: Summary) =>
  p.tasks.filter((t) => ['Running', 'Queued', 'Remote'].includes(t.state)).length

export function Overview({ page, projects }: { page: string; projects: Summary[] }) {
  const sum = (f: (p: Summary) => number) => projects.reduce((n, p) => n + f(p), 0)
  const accepted = sum((p) => p.accepted)
  const minutes = sum((p) => p.minutes)
  const attempts = sum((p) => p.attempts)
  const recorded = sum((p) => p.recorded)
  const records = projects
    .flatMap((p) => p.tasks.map((t) => ({ p, t })))
    .sort((a, b) => (b.t.startedAt || '').localeCompare(a.t.startedAt || ''))
  const queue =
    page === 'Inbox'
      ? records.filter(({ t }) => ['Draft', 'Review', 'Blocked'].includes(t.state))
      : page === 'Activity' && location.hash === '#Activity/running'
        ? records.filter(({ t }) => ['Queued', 'Remote', 'Running'].includes(t.state))
        : page === 'Activity' && location.hash === '#Activity/accepted'
          ? records.filter(({ t }) => t.state === 'Accepted')
          : records
  const stats = [
    { name: 'Needs attention', value: sum(needs), icon: Inbox },
    { name: 'In progress', value: sum(running), icon: CircleDot },
    { name: 'Accepted', value: accepted, icon: CircleCheck },
    {
      name: 'Minutes / accepted',
      value: accepted && attempts === recorded ? (minutes / accepted).toFixed(1) : '—',
      icon: Timer
    }
  ]
  return (
    <>
      {['Home', 'Analytics'].includes(page) && (
        <div className="summary-grid" aria-label="Workspace totals">
          {stats.map((s, i) => (
            <a key={s.name} href={['#Inbox', '#Activity/running', '#Activity/accepted', '#Analytics'][i]}>
              <s.icon size={17} />
              <span>{s.name}</span>
              <strong>{s.value}</strong>
            </a>
          ))}
        </div>
      )}
      {page === 'Activity' && (
        <nav className="filters" aria-label="Activity filters">
          {['All', 'Running', 'Accepted'].map((label) => (
            <a
              key={label}
              href={label === 'All' ? '#Activity' : '#Activity/' + label.toLowerCase()}
              aria-current={
                (location.hash.split('/')[1] ?? 'all') === label.toLowerCase() ? 'page' : undefined
              }
            >
              {label}
            </a>
          ))}
        </nav>
      )}
      {page === 'Home' ? null : page === 'Analytics' ? (
        <section className="panel">
          <h2>Developer attention</h2>
          <p>
            {minutes} recorded minutes · {recorded} of {attempts} closed items timed. Averages appear when all
            items have a time and at least one is accepted.
          </p>
          {projects.map((p) => (
            <a className="event" key={p.id} href={'#' + p.id + '/Work%20plan'}>
              <ChartNoAxesCombined />
              <span>
                {p.name}
                <small>
                  {p.minutes} min recorded · {p.accepted} accepted · {p.attempts} closed
                </small>
              </span>
              <ArrowUpRight />
            </a>
          ))}
        </section>
      ) : (
        <section className="panel">
          {page === 'Inbox' && <h2>Tasks to review</h2>}
          {page === 'Improvements' ? (
            <>
              <h2>Workflow suggestions</h2>
              <p>
                Repeated outcomes are grouped by project. Inspect the supporting tasks before changing a skill
                or workflow.
              </p>
              {projects
                .filter((p) => p.improvements)
                .map((p) => (
                  <a key={p.id} className="event" href={'#' + p.id + '/Inbox'}>
                    {p.name} · {p.improvements} open
                    <ArrowUpRight />
                  </a>
                ))}
              {!sum((p) => p.improvements) && <p>No open suggestions yet.</p>}
            </>
          ) : (
            <>
              {!queue.length && (
                <p>
                  {page === 'Inbox'
                    ? 'No draft decisions, blockers or reviews.'
                    : 'No work items in this view.'}
                </p>
              )}
              {queue.map(({ p, t }) => (
                <a key={t.id} className="event" href={'#' + p.id + '/Work%20plan'}>
                  <CircleDot size={17} />
                  <span>
                    {t.title}
                    <small>
                      {p.name} · {t.repository} {t.model}
                    </small>
                  </span>
                  <b className="badge" data-state={t.state}>
                    {t.state}
                  </b>
                </a>
              ))}
            </>
          )}
        </section>
      )}
    </>
  )
}
