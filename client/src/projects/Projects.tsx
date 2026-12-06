import { useEffect, useState } from 'react'
import { ArrowUpRight, BookMarked, ChevronRight, Plus, Search } from 'lucide-react'
import { listProjects, projectName, type Project } from './api'
import { Register } from './Register'
import { Dialog } from '../Dialog'
import diagram from './diagram.svg'

export function Projects() {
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
        <h2>Projects</h2>
        {projects?.length ? add : null}
      </div>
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
          <img src={diagram} alt="" />
        </section>
      ) : (
        <>
          <div className="row tools">
            <div className="search">
              <Search size={17} />
              <input
                type="search"
                aria-label="Find a repository"
                maxLength={140}
                value={search}
                onChange={(e) => setSearch(e.target.value)}
                placeholder="Find a repository…"
              />
            </div>
            <span>
              {filtered?.length} of {projects.length}
            </span>
          </div>
          <div className="list">
            {filtered?.length ? (
              filtered.map((p) => (
                <button className="project" key={p.id} onClick={() => setSelected(p)}>
                  <span className="repo">
                    <BookMarked size={20} />
                  </span>
                  <span className="summary">
                    <strong>{projectName(p)}</strong>
                    <span>{p.goal}</span>
                  </span>
                  <ChevronRight size={18} />
                </button>
              ))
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
