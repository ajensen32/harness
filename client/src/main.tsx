import { createRoot } from 'react-dom/client'
import { useState } from 'react'
import { Activity, Moon, Sun } from 'lucide-react'
import { Projects } from './projects/Projects'
import { Runtime } from './runtime/Runtime'
import '@fontsource-variable/inter/index.css'
import './style.css'

function Workspace() {
  const [runtime, showRuntime] = useState(false)
  const [dark, setDark] = useState(() => localStorage.getItem('mode') === 'dark')
  function changeTheme() {
    localStorage.setItem('mode', dark ? 'light' : 'dark')
    setDark(!dark)
  }
  return <div className="workspace" data-theme={dark ? 'dark' : 'light'}>
    <header>
      <div className="bar">
        <div className="brand"><svg width="28" height="28" viewBox="0 0 28 28" aria-hidden="true">
          <path fill="currentColor" d="M2 6 9 2v10l10-6v-1l7-4v21l-7 4V14L9 20v3l-7 4z"/>
        </svg>Harness</div>
        <span className="crumb">Local workspace</span>
        <button className="subtle" onClick={() => showRuntime(true)}><Activity size={16}/>Runtime</button>
        <button className="icon" aria-label={dark ? 'Use light theme' : 'Use dark theme'} onClick={changeTheme}>
          {dark ? <Sun/> : <Moon/>}
        </button>
      </div>
    </header>
    <main><Projects/></main>
    {runtime && <Runtime close={() => showRuntime(false)}/>}
  </div>
}

createRoot(document.getElementById('root')!).render(<Workspace/>)
