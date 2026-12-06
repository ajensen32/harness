export type Project = {
  name?: string
  id: string
  repository: string
  goal: string
  createdAt: string
  localOnly: boolean
  localPath?: string
}

export async function listProjects(signal: AbortSignal): Promise<Project[]> {
  const response = await fetch('/api/projects', { signal })
  if (!response.ok) throw new Error('Could not load projects.')
  return response.json()
}

export async function registerProject(
  repository: string,
  goal: string,
  localPath?: string,
  name?: string
): Promise<Project> {
  const response = await fetch('/api/projects', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ repository, goal, localPath, name })
  })
  if (response.status === 409)
    throw new Error((await response.json()).title || 'This repository is already in your workspace.')
  if (response.status === 400) throw new Error('Enter a valid owner/name and a project goal.')
  if (!response.ok) throw new Error('Could not save this project. Try again.')
  return response.json()
}

export const projectName = (p: Project) =>
  p.name || (p.localOnly ? p.localPath?.split(/[\\/]/).pop() || p.repository : p.repository)

export type Discovery = {
  checkouts: { name: string; path: string; repository?: string; branch?: string; revision?: string }[]
  repositories: string[]
  account?: string
  notice?: string
}

export async function discover(github: boolean, folder: string): Promise<Discovery> {
  const response = await fetch('/api/repositories?' + new URLSearchParams({ github: String(github), folder }))
  if (!response.ok) throw new Error((await response.json()).title || 'Discovery failed.')
  return response.json()
}
