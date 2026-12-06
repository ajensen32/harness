import { useEffect, useState } from 'react'
import {
  Activity,
  Bot,
  ChartColumn,
  ChevronDown,
  Folder,
  FolderOpen,
  House,
  Inbox,
  Menu,
  Moon,
  PanelLeftClose,
  PanelLeftOpen,
  Settings,
  Sun
} from 'lucide-react'
import { needs, type Summary } from '../overview/Overview'
import { Sheet, useNarrow } from './Sheet'
import logo from '../tenaska.svg'
import './navigation.css'

const destinations = { Home: House, Inbox, Agents: Bot, Activity, Analytics: ChartColumn }
export function pageFor(route: string) {
  if (route === 'Improvements') return 'Inbox'
  return route === 'Settings' || Object.hasOwn(destinations, route) ? route : 'Home'
}

type Props = {
  page: string
  project: string
  projects: Summary[]
  openTurns: string[]
  compact: boolean
  toggle: () => void
}

function Rail({
  page,
  project,
  projects,
  openTurns,
  compact,
  toggle,
  close
}: Props & { close?: () => void }) {
  const [folded, fold] = useState(false)
  const count = projects.reduce((sum, p) => sum + needs(p), 0)
  return (
    <aside className="rail">
      {!close && (
        <div className="rail-top">
          {!compact && (
            <a className="wordmark" href="#Home">
              <img src={logo} alt="Tenaska" />
              <span>Harness</span>
            </a>
          )}
          <button
            className="icon"
            title={compact ? 'Expand sidebar' : 'Collapse sidebar'}
            aria-label={compact ? 'Expand sidebar' : 'Collapse sidebar'}
            onClick={toggle}
          >
            {compact ? <PanelLeftOpen /> : <PanelLeftClose />}
          </button>
        </div>
      )}
      <nav aria-label="Workspace">
        {Object.entries(destinations).map(([name, Icon]) => (
          <a
            key={name}
            href={'#' + name}
            title={name}
            aria-label={name}
            aria-current={!project && page === name ? 'page' : undefined}
            onClick={close}
          >
            <Icon />
            <span>{name}</span>
            {name === 'Inbox' && count > 0 && <b>{count}</b>}
          </a>
        ))}
      </nav>
      {compact ? (
        <button
          className="icon project-expand"
          aria-label="Show projects"
          title="Show projects"
          onClick={toggle}
        >
          <FolderOpen />
        </button>
      ) : (
        <>
          <button className="rail-group" aria-expanded={!folded} onClick={() => fold(!folded)}>
            Projects
            <ChevronDown />
          </button>
          {!folded && (
            <nav aria-label="Projects" className="rail-projects">
              {projects.map((p) => (
                <a
                  key={p.id}
                  title={p.name}
                  href={'#' + p.id}
                  aria-current={project === p.id ? 'page' : undefined}
                  onClick={close}
                >
                  {project === p.id ? <FolderOpen /> : <Folder />}
                  <span>{p.name}</span>
                  {openTurns.includes(p.id) && (
                    <i aria-label="Open draft or turn" title="Open draft or turn" className="turn-dot" />
                  )}
                </a>
              ))}
              {!projects.length && (
                <a href="#Home" onClick={close}>
                  All projects
                </a>
              )}
            </nav>
          )}
        </>
      )}
      <nav className="rail-end" aria-label="Preferences">
        <a
          href="#Settings"
          aria-label="Settings"
          title="Settings"
          aria-current={!project && page === 'Settings' ? 'page' : undefined}
          onClick={close}
        >
          <Settings />
          <span>Settings</span>
        </a>
      </nav>
    </aside>
  )
}

export function Navigation(props: Props) {
  const narrow = useNarrow('(max-width: 880px)')
  const [open, show] = useState(false)
  useEffect(() => {
    show(false)
  }, [narrow, props.project, props.page])
  if (!narrow) return <Rail {...props} />
  return (
    <>
      <button className="hamburger icon" aria-label="Menu" aria-expanded={open} onClick={() => show(true)}>
        <Menu />
      </button>
      {open && (
        <Sheet title="Navigation" side="left" close={() => show(false)}>
          <Rail {...props} compact={false} close={() => show(false)} />
        </Sheet>
      )}
    </>
  )
}

export function TopBar({ dark, onTheme, project }: { dark: boolean; onTheme: () => void; project?: string }) {
  return (
    <header className="top-bar">
      <a href="#Home">Workspace</a>
      <span className="crumb-divider" aria-hidden="true">
        /
      </span>
      <span className="location">{project || 'Projects'}</span>
      <button
        className="subtle runtime"
        title="Copilot runtime"
        aria-label="Runtime"
        onClick={() => (location.hash = 'Settings')}
      >
        <Activity />
        <span>Runtime</span>
      </button>
      <button
        className="icon"
        title={dark ? 'Use light theme' : 'Use dark theme'}
        aria-label={dark ? 'Use light theme' : 'Use dark theme'}
        onClick={onTheme}
      >
        {dark ? <Sun /> : <Moon />}
      </button>
    </header>
  )
}
