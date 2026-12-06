import { useEffect, useState } from 'react'
import { CircleCheck, Clock3 } from 'lucide-react'
import { Markdown } from '../delivery/Markdown'
import type { ImproverRun, ReviewPulse } from './api'

const clock = (at: string) => new Date(at).toLocaleTimeString()

function Elapsed({ since }: { since: string }) {
  const [now, set] = useState(Date.now)
  useEffect(() => {
    const id = setInterval(() => set(Date.now()), 1000)
    return () => clearInterval(id)
  }, [])
  return <span>{Math.max(0, Math.floor((now - Date.parse(since)) / 1000))}s elapsed</span>
}

export function RunDetails({
  run,
  pulse,
  open = false
}: {
  run: ImproverRun
  pulse?: ReviewPulse
  open?: boolean
}) {
  const active = run.status === 'Running' || run.status === 'Queued'
  const trace = active && pulse ? pulse.steps : (run.trace ?? [])
  const assessment = run.assessment
  const cited = new Set(assessment?.evidenceIds.map((id) => id.toLowerCase()))
  const [expanded, expand] = useState(open)
  useEffect(() => {
    if (open) expand(true)
  }, [open])
  return (
    <>
      {active && (
        <div className="live-review">
          <div role="status">
            <Clock3 size={15} />
            {trace.at(-1)?.summary ??
              (run.status === 'Queued' ? 'Waiting for the review worker' : 'Preparing the review')}
          </div>
          <div className="review-clock">
            <Elapsed since={run.startedAt ?? run.queuedAt} />
            {!!pulse?.characters && <span>{pulse.characters.toLocaleString()} characters received</span>}
          </div>
        </div>
      )}
      {assessment ? (
        <div className="assessment">
          <h3>Why this result</h3>
          <p>{assessment.rationale}</p>
          <dl>
            <div>
              <dt>Checked</dt>
              <dd>{assessment.checked}</dd>
            </div>
            <div>
              <dt>Limits</dt>
              <dd>{assessment.limitations}</dd>
            </div>
          </dl>
        </div>
      ) : (
        !active &&
        !run.failure &&
        run.status !== 'Cancelled' && (
          <p className="prior-review">
            This earlier run did not record a separate explanation. Run it again for an evidence summary.
          </p>
        )
      )}
      <details
        className="run-detail"
        open={active || expanded}
        onToggle={(e) => {
          if (!active) expand(e.currentTarget.open)
        }}
      >
        <summary>Review activity and evidence</summary>
        <h3>Review activity</h3>
        <ol className="review-events">
          <li>
            <time>{clock(run.queuedAt)}</time>
            <span>Review queued</span>
          </li>
          {run.startedAt && (
            <li>
              <time>{clock(run.startedAt)}</time>
              <span>Review started</span>
            </li>
          )}
          {trace.map((step) => (
            <li key={step.id}>
              <time>{clock(step.at)}</time>
              <span>{step.summary.replace(/\b1 findings\b/, '1 finding')}</span>
            </li>
          ))}
          {run.completedAt && (
            <li>
              <time>{clock(run.completedAt)}</time>
              <strong>{run.status}</strong>
            </li>
          )}
        </ol>
        {run.report && (
          <div className="improver-report">
            <h3>Findings report</h3>
            <dl>
              {Object.entries({
                'Expected workflow': run.report.expectedWorkflow,
                'Observed behavior': run.report.observedBehavior,
                Impact: run.report.impact,
                'Likely cause': run.report.likelyCause,
                Uncertainty: run.report.uncertainty,
                'Smallest fix': run.report.smallestFix,
                Reproduction: run.report.reproduction,
                'Successful control': run.report.successfulControl,
                'Improvement measure': run.report.improvementMeasure,
                Rollback: run.report.rollback
              }).map(([label, value]) => (
                <div key={label}>
                  <dt>{label}</dt>
                  <dd>{value ? <Markdown text={value} /> : 'Not provided'}</dd>
                </div>
              ))}
            </dl>
          </div>
        )}
        <h3>Source activity · {run.timeline.length}</h3>
        {!run.timeline.length && (
          <p>
            {active ? 'The source will appear when the review starts.' : 'No source events were recorded.'}
          </p>
        )}
        <ol className="source-events">
          {run.timeline.map((event) => (
            <li key={event.id}>
              <div>
                <strong>{event.kind}</strong>
                <time>{clock(event.at)}</time>
                {cited.has(event.id.toLowerCase()) && (
                  <span>
                    <CircleCheck size={13} /> Cited
                  </span>
                )}
              </div>
              <Markdown text={event.summary} />
            </li>
          ))}
        </ol>
      </details>
    </>
  )
}
