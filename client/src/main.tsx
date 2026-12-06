import { Navigation, TopBar, pageFor } from './layout/Navigation'
import { InboxView } from './overview/InboxView'
import { createRoot } from 'react-dom/client'
import { lazy, Suspense, useCallback, useEffect, useState } from 'react'
import { Projects } from './projects/Projects'
import { Runtime } from './runtime/Runtime'
import { Board } from './delivery/Board'
import { api } from './delivery/api'
import { Overview, type Summary } from './overview/Overview'
import '@fontsource-variable/nunito-sans/index.css'
import '@fontsource/barlow-semi-condensed/latin-500.css'
import '@fontsource/barlow-semi-condensed/latin-600.css'
import './style.css'
import './workspace.css'
import './shell.css'
import './brand.css'
import './layout/theme.css'
import './overview/overview.css'
import './delivery/conversation.css'

const AgentsPage = lazy(() =>
  import('./agents/AgentsPage').then(({ AgentsPage }) => ({ default: AgentsPage }))
)

function Workspace() {
  const [current, select] = useState(location.hash.slice(1))
  const [loaded, setLoaded] = useState(false)
  const [projects, set] = useState<Summary[]>([])
  const [error, fail] = useState('')
  const [compact, collapse] = useState(() => localStorage.getItem('rail') === 'compact')
  const [dark, setDark] = useState(localStorage.getItem('mode') === 'dark')
  const [openTurns, keep] = useState<string[]>([])
  const retain = useCallback((id: string, active: boolean) => {
    keep((previous) =>
      previous.includes(id) === active
        ? previous
        : active
          ? [...previous, id]
          : previous.filter((p) => p !== id)
    )
  }, [])
  const [route, tab, revision] = current.split('/')
  const project = /^[\da-f-]{36}$/i.test(route) ? route : ''
  const page = pageFor(route)
  const activeName = projects.find((p) => p.id === project)?.name
  useEffect(() => {
    if (project && activeName) localStorage.setItem('recent-project', project)
  }, [project, activeName])
  useEffect(() => {
    const change = () => {
      select(location.hash.slice(1))
    }
    window.addEventListener('hashchange', change)
    return () => window.removeEventListener('hashchange', change)
  }, [])
  useEffect(() => {
    const ctrl = new AbortController()
    const reload = () =>
      api<Summary[]>('overview', undefined, ctrl.signal)
        .then((rows) => {
          set(rows)
          setLoaded(true)
          fail('')
        })
        .catch((e) => {
          if (!ctrl.signal.aborted) fail(e.message)
        })
    void reload()
    const timer = setInterval(reload, 15000)
    window.addEventListener('harness-update', reload)
    return () => {
      clearInterval(timer)
      ctrl.abort()
      window.removeEventListener('harness-update', reload)
    }
  }, [current])
  return (
    <div
      className="workspace shell"
      data-theme={dark ? 'dark' : 'light'}
      data-rail={compact ? 'compact' : 'expanded'}
    >
      <Navigation
        {...{ project, projects, openTurns, compact, page }}
        toggle={() => {
          localStorage.setItem('rail', compact ? 'expanded' : 'compact')
          collapse(!compact)
        }}
      />
      <div className="surface">
        <TopBar
          project={project ? activeName || 'Project' : page}
          dark={dark}
          onTheme={() => {
            setDark(!dark)
            localStorage.setItem('mode', dark ? 'light' : 'dark')
          }}
        />
        <main>
          {error && (
            <div role="alert">
              {error} <button onClick={() => window.dispatchEvent(new Event('harness-update'))}>Retry</button>
            </div>
          )}
          {Array.from(new Set([...openTurns, project].filter(Boolean))).map((id) => (
            <div hidden={id !== project} key={id}>
              <Board
                focusPlan={tab === 'Plan' ? revision : undefined}
                id={id}
                retain={retain}
                visible={id === project}
                initial={
                  tab === 'Inbox'
                    ? 'Inbox'
                    : tab === 'Browser'
                      ? 'Browser'
                      : tab === 'Work%20plan'
                        ? 'Work plan'
                        : 'Discussion'
                }
              />
            </div>
          ))}
          {project ? null : page === 'Settings' ? (
            <Runtime projectId="" projects={projects} />
          ) : !loaded && !error && page !== 'Agents' ? (
            <section className="panel loading-panel" role="status">
              Loading workspace…
            </section>
          ) : (
            <>
              {page !== 'Home' && (
                <div className="heading">
                  <h1>{page}</h1>
                </div>
              )}
              {page === 'Inbox' ? (
                <InboxView projects={projects} filter={route === 'Improvements' ? 'Improvements' : tab} />
              ) : page === 'Home' ? (
                <Projects summaries={projects} />
              ) : page === 'Agents' ? (
                <Suspense
                  fallback={
                    <section className="panel loading-panel" role="status">
                      Loading agents…
                    </section>
                  }
                >
                  <AgentsPage />
                </Suspense>
              ) : (
                <Overview page={page} projects={projects} />
              )}
            </>
          )}
        </main>
      </div>
    </div>
  )
}
createRoot(document.getElementById('root')!).render(<Workspace />)
