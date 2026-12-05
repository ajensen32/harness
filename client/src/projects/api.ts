export type Project = { id: string; repository: string; goal: string; createdAt: string }

export async function listProjects(signal: AbortSignal): Promise<Project[]> {
  const response = await fetch('/api/projects', { signal })
  if (!response.ok) throw new Error('Could not load projects.')
  return response.json()
}

export async function registerProject(repository: string, goal: string): Promise<Project> {
  const response = await fetch('/api/projects', {
    method: 'POST', headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ repository, goal })
  })
  if (response.status === 409) throw new Error('This repository is already in your workspace.')
  if (response.status === 400) throw new Error('Enter a valid owner/name and a project goal.')
  if (!response.ok) throw new Error('Could not save this project. Try again.')
  return response.json()
}
