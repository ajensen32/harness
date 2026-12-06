import type { ImproverRun } from './api'

export function RunDetails({ run, open = false }: { run: ImproverRun; open?: boolean }) {
  return (
    <details className="run-detail" open={open}>
      <summary>Inputs and trace</summary>
      <h3>Redacted input snapshot</h3>
      <pre>
        {run.inputSnapshot ||
          (run.status === 'Queued' ? 'Saved when this review starts.' : 'No snapshot was captured.')}
      </pre>
      <h3>Timeline</h3>
      {!run.timeline.length ? (
        <p>No timeline events recorded.</p>
      ) : (
        <ol>
          {run.timeline.map((event) => (
            <li key={event.id}>
              <time>{new Date(event.at).toLocaleString()}</time> <b>{event.kind}</b> · {event.summary}
            </li>
          ))}
        </ol>
      )}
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
                <dd>{value || 'Not provided'}</dd>
              </div>
            ))}
          </dl>
        </div>
      )}
    </details>
  )
}
