import { useEffect, useState } from 'react'
import { api, type BoardData, type Submit } from '../delivery/api'
import { QuestionForm } from '../delivery/QuestionForm'
import type { Summary } from './Overview'

export function PendingDecisions({ project, filter }: { project: Summary; filter: string }) {
  const [state, show] = useState<BoardData>()
  const [error, fail] = useState('')
  const [busy, lock] = useState(false)
  const pending = project.pending?.join(',')
  useEffect(() => {
    if ((!project.questions && filter !== 'Handled') || busy) return
    fail('')
    const ctrl = new AbortController()
    api<BoardData>(project.id, undefined, ctrl.signal)
      .then((next) => {
        if (!ctrl.signal.aborted) show(next)
      })
      .catch((e) => {
        if (!ctrl.signal.aborted) fail(e.message)
      })
    return () => ctrl.abort()
  }, [project.id, project.questions, pending, busy, filter])
  const submit: Submit = async (action, payload) => {
    if (!state || busy) return false
    lock(true)
    fail('')
    try {
      show(await api<BoardData>(action, { ...payload, version: state.version, projectId: project.id }))
      window.dispatchEvent(new Event('harness-update'))
      return true
    } catch (e) {
      fail((e as Error).message)
      return false
    } finally {
      lock(false)
    }
  }
  const questions = state?.board.questions.filter((q) =>
    filter === 'Handled' ? !!q.answer : !q.answer && (filter === 'Deferred' ? q.deferred : !q.deferred)
  )
  const interrupted = filter === 'Needs you' && project.interruptions?.length
  if (!questions && !interrupted && !error) return <p role="status">Loading {project.name}…</p>
  if (!questions?.length && !interrupted && !error) return null
  return (
    <div className="global-questions">
      <a className="event" href={'#' + project.id + '/Inbox'}>
        {project.name}
      </a>
      {filter === 'Needs you' &&
        project.interruptions?.map((msg, i) => (
          <a key={i} className="event" href={'#' + project.id}>
            {msg} · Open request
          </a>
        ))}
      {error && <p role="alert">{error}</p>}
      {state &&
        questions?.map((q) => (
          <article key={q.id}>
            <QuestionForm
              question={q}
              submit={submit}
              locked={busy}
              invalidates={state.board.items.some((i) => ['Draft', 'Queued'].includes(i.state))}
            />
          </article>
        ))}
    </div>
  )
}
