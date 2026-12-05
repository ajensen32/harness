import { createRoot } from 'react-dom/client'
import { useEffect, useState } from 'react'
import { Activity, Moon, Sun } from 'lucide-react'
import { Projects } from './projects/Projects'
import { Runtime } from './runtime/Runtime'
import '@fontsource-variable/inter/index.css'
import './style.css'
import './workspace.css'
import logo from './tenaska.svg'
import { Board } from './delivery/Board'

function Workspace() {
  const [current, select] = useState(location.hash.slice(1))
  useEffect(() => {
    const change = () => select(location.hash.slice(1))
    window.addEventListener('hashchange', change)
    return () => window.removeEventListener('hashchange', change)
  }, [])
  const [runtime, showRuntime] = useState(false)
  const [dark, setDark] = useState(() => localStorage.getItem('mode') === 'dark')
  function changeTheme() {
    localStorage.setItem('mode', dark ? 'light' : 'dark')
    setDark(!dark)
  }
  return <div className="workspace" data-theme={dark ? 'dark' : 'light'}>
    <header>
      <div className="bar">
        <a className="brand" href="#" aria-label="Tenaska Harness projects"><img src={logo} alt="Tenaska"/><span>Harness</span></a>
        <span className="crumb">Local workspace</span>
        <button className="subtle" onClick={() => showRuntime(true)}><Activity size={16}/>Runtime</button>
        <button className="icon" aria-label={dark ? 'Use light theme' : 'Use dark theme'} onClick={changeTheme}>
          {dark ? <Sun/> : <Moon/>}
        </button>
      </div>
    </header>
    <main>{current ? <Board key={current} id={current}/> : <Projects/>}</main>
    {runtime && <Runtime projectId={current} close={() => showRuntime(false)}/>}
  </div>
}

createRoot(document.getElementById('root')!).render(<Workspace/>)
