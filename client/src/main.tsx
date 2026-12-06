import { ImproverInbox } from './agents/ImproverInbox'
import { createRoot } from 'react-dom/client'
import { lazy, Suspense, useCallback, useEffect, useState } from 'react'
import {
  Activity,
  Bot,
  ChartColumn,
  ChevronRight,
  House,
  Inbox,
  Lightbulb,
  Menu,
  Moon,
  Settings,
  Sun,
  FolderGit2
} from 'lucide-react'
import { Projects } from './projects/Projects'
import { Runtime } from './runtime/Runtime'
import { Board } from './delivery/Board'
import { api } from './delivery/api'
import { Overview, needs, type Summary } from './overview/Overview'
import '@fontsource-variable/nunito-sans/index.css'
import '@fontsource/barlow-semi-condensed/latin-500.css'
import '@fontsource/barlow-semi-condensed/latin-600.css'
import logo from './tenaska.svg'
import './style.css'
import './workspace.css'
import './shell.css'
import './brand.css'

const AgentsPage = lazy(() =>
  import('./agents/AgentsPage').then(({ AgentsPage }) => ({ default: AgentsPage }))
)

const pages = {
  Home: House,
  Inbox,
  Agents: Bot,
  Activity,
  Improvements: Lightbulb,
  Analytics: ChartColumn,
  Settings
}
function Workspace() {
  const [current, select] = useState(location.hash.slice(1))
  const [loaded, setLoaded] = useState(false)
  const [projects, set] = useState<Summary[]>([])
  const [error, fail] = useState('')
  const [menu, open] = useState(false)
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
  const page = Object.hasOwn(pages, route) ? route : 'Home'
  useEffect(() => {
    const change = () => {
      select(location.hash.slice(1))
      open(false)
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
  const count = projects.reduce((v, p) => v + needs(p), 0)
  return (
    <div className="workspace shell" data-theme={dark ? 'dark' : 'light'}>
      <aside className={'rail ' + (menu ? 'expanded' : '')}>
        <a className="wordmark" href="#Home" onClick={() => open(false)}>
          <img src={logo} alt="Tenaska" />
          <span>Harness</span>
        </a>
        <nav aria-label="Workspace">
          {Object.entries(pages).map(([name, Icon]) => (
            <a
              key={name}
              href={'#' + name}
              aria-current={!project && page === name ? 'page' : undefined}
              onClick={() => open(false)}
            >
              <Icon />
              {name}
              {name === 'Inbox' && count > 0 && <b>{count}</b>}
            </a>
          ))}
        </nav>
        <div className="rail-label">Projects</div>
        <nav aria-label="Projects">
          {projects.map((p) => (
            <a
              key={p.id}
              title={p.name}
              href={'#' + p.id}
              aria-current={project === p.id ? 'page' : undefined}
              onClick={() => open(false)}
            >
              <FolderGit2 />
              <span>{p.name}</span>
              {openTurns.includes(p.id) && <span aria-label="Active conversation" className="turn-dot" />}
            </a>
          ))}
        </nav>
        <a className="rail-bottom" href="#Settings">
          <Settings />
          GitHub Copilot
        </a>
      </aside>
      {menu && <button className="scrim" onClick={() => open(false)} aria-label="Close menu" />}
      <div className="surface">
        <header>
          <button
            className="icon hamburger"
            aria-label="Menu"
            aria-expanded={menu}
            onClick={() => open(!menu)}
          >
            <Menu />
          </button>
          <a href="#Home">Workspace</a>
          <ChevronRight size={14} />
          <span>{project ? 'Project' : page}</span>
          <button className="subtle runtime" onClick={() => (location.hash = 'Settings')}>
            <Activity />
            Runtime
          </button>
          <button
            className="icon"
            aria-label={dark ? 'Use light theme' : 'Use dark theme'}
            onClick={() => {
              setDark(!dark)
              localStorage.setItem('mode', dark ? 'light' : 'dark')
            }}
          >
            {dark ? <Sun /> : <Moon />}
          </button>
        </header>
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
                initial={tab === 'Inbox' ? 'Inbox' : tab === 'Work%20plan' ? 'Work plan' : 'Discussion'}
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
              <div className="heading">
                <div className="kicker">Engineering workspace</div>
                <h1>{page === 'Home' ? 'Overview' : page}</h1>
              </div>
              {page === 'Inbox' && <ImproverInbox />}
              {page === 'Agents' ? (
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
              {page === 'Home' && <Projects />}
            </>
          )}
        </main>
      </div>
    </div>
  )
}
createRoot(document.getElementById('root')!).render(<Workspace />)
