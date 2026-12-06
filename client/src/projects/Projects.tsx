import { useEffect, useState } from 'react'
import { ArrowUpRight, GitBranch, Folder, Lightbulb, ChevronRight, Plus, Search, History } from 'lucide-react'
import { listProjects, projectName, type Project } from './api'
import { Register } from './Register'
import { Overview, needs, running, type Summary } from '../overview/Overview'
import { Dialog } from '../Dialog'

export function Projects({ summaries }: { summaries: Summary[] }) {
  const previous = summaries.find((p) => p.id === localStorage.getItem('recent-project'))
  const [projects, setProjects] = useState<Project[]>()
  const [failed, setFailed] = useState(false)
  const [adding, setAdding] = useState(false)
  const [search, setSearch] = useState('')
  const [selected, setSelected] = useState<Project>()
  useEffect(() => {
    const controller = new AbortController()
    listProjects(controller.signal)
      .then(setProjects)
      .catch(() => {
        if (!controller.signal.aborted) setFailed(true)
      })
    return () => controller.abort()
  }, [])
  const filtered = projects?.filter((p) => projectName(p).toLowerCase().includes(search.trim().toLowerCase()))
  const add = (
    <button className="primary" onClick={() => setAdding(true)}>
      <Plus />
      Add project
    </button>
  )
  return (
    <>
      <div className="row heading">
        <h1>Overview</h1>
        {projects?.length ? add : null}
      </div>
      {!!summaries.length && <Overview page="Home" projects={summaries} />}
      {previous && (
        <a className="resume-link" href={'#' + previous.id}>
          <History />
          <span>Resume</span>
          <strong>{previous.name}</strong>
          <ChevronRight />
        </a>
      )}
      {failed ? (
        <div role="alert">
          Could not load projects. <button onClick={() => location.reload()}>Retry</button>
        </div>
      ) : !projects ? (
        <p role="status">Loading projects…</p>
      ) : projects.length === 0 ? (
        <section className="welcome">
          <div>
            <h2>Add your first project</h2>
            <p>
              Start with an idea, a GitHub repository or a local folder. Plan changes together and review
              cloud work here.
            </p>
            {add}
          </div>
        </section>
      ) : (
        <>
          <div className="row tools project-tools">
            <h2>
              Projects <span className="count">{projects.length}</span>
            </h2>
            <div className="search">
              <Search size={17} />
              <input
                type="search"
                aria-label="Find a repository"
                maxLength={140}
                value={search}
                onChange={(e) => setSearch(e.target.value)}
                placeholder="Find a project…"
              />
            </div>
          </div>
          <div className="list">
            {filtered?.length ? (
              filtered.map((p) => {
                const totals = summaries.find((x) => x.id === p.id)
                const Icon = p.localPath ? Folder : p.localOnly ? Lightbulb : GitBranch
                return (
                  <button className="project" key={p.id} onClick={() => setSelected(p)}>
                    <span className="repo">
                      <Icon size={18} />
                    </span>
                    <span className="summary">
                      <strong>{projectName(p)}</strong>
                      <span>{p.goal}</span>
                    </span>
                    {totals && (
                      <span className="project-signals">
                        {running(totals) > 0 && <span data-state="Running">{running(totals)} running</span>}
                        {needs(totals) > 0 && <span data-state="Review">{needs(totals)} pending</span>}
                      </span>
                    )}
                    <ChevronRight size={18} />
                  </button>
                )
              })
            ) : (
              <p>No matching repositories.</p>
            )}
          </div>
        </>
      )}
      {adding && (
        <Register
          close={() => setAdding(false)}
          saved={(p) => {
            window.dispatchEvent(new Event('harness-update'))
            setProjects((current) => [p, ...(current ?? [])])
            setAdding(false)
            setSearch('')
          }}
        />
      )}
      {selected && (
        <Dialog title={projectName(selected)} close={() => setSelected(undefined)}>
          <h3>Project goal</h3>
          <p className="goal">{selected.goal}</p>
          <div className="row detail">
            <span>Added {new Date(selected.createdAt).toLocaleDateString()}</span>
            {!selected.localOnly && (
              <a href={'https://github.com/' + selected.repository} target="_blank" rel="noreferrer">
                Open on GitHub <ArrowUpRight size={15} />
              </a>
            )}
          </div>
          {selected.localPath && <p className="path">{selected.localPath}</p>}
          <button
            className="primary open"
            onClick={() => {
              location.hash = selected.id
            }}
          >
            Open workspace <ChevronRight />
          </button>
        </Dialog>
      )}
    </>
  )
}
