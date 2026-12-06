import { expect, test } from '@playwright/test'
import type { BoardData } from '../src/delivery/api'

test('inspect request coverage, task revisions, redacted activity and Markdown export', async ({
  page,
  request
}) => {
  const project = await (
    await request.post('/api/projects', {
      data: { repository: 'demo/inspector', goal: 'Track a small feature' }
    })
  ).json()
  const state: BoardData = await (await request.get('/api/delivery/' + project.id)).json()
  const at = new Date().toISOString()
  state.board.requests = [
    {
      id: 'request-1',
      text: 'Add a settings panel',
      model: 'claude-haiku-4.5',
      account: 'fixture',
      status: 'Working',
      created: at,
      contextSources: ['https://example.test/source'],
      requirements: [
        { id: 'R1', text: 'The panel saves preferences.', source: 'https://example.test/acceptance' },
        { id: 'R2', text: 'Keep the keyboard focus visible.' }
      ]
    }
  ]
  const previous = {
    id: 'task-v1',
    requestId: 'request-1',
    title: 'Implement settings',
    scope: 'Build the first panel.',
    acceptance: 'Preferences persist after refresh.',
    dependencies: [],
    state: 'Superseded',
    target: '',
    repository: 'demo/inspector',
    files: ['src/Settings.tsx'],
    exclusions: '',
    revision: 1,
    planVersion: 1,
    verified: false,
    integrated: false,
    requirementIds: ['R1']
  }
  const current = {
    ...previous,
    id: 'task-v2',
    previousId: previous.id,
    scope: 'Build an accessible settings panel.',
    state: 'Draft',
    revision: 2,
    planVersion: 2,
    changes: ['Add preference controls', 'Persist changes'],
    approach: 'Use the existing settings store.',
    risks: 'Saved values may be stale.',
    rollback: 'Revert the panel changes.',
    requirementIds: ['R1', 'R2']
  }
  state.board.items = [
    previous,
    current,
    {
      ...previous,
      id: 'standalone',
      title: 'Legacy standalone',
      state: 'Review',
      requestId: undefined,
      review: '<function_calls> I ran the tests and all passed.',
      evidence: '+const count = 1'
    }
  ]
  state.board.history.push({
    role: 'Copilot',
    text: 'Plan ready. Authorization header: Bearer supersecrettoken123456789',
    requestId: 'request-1',
    at,
    steps: [{ kind: 'tool', text: 'Checked approved settings source', at }]
  })
  await page.route('**/api/delivery/runtime*', (route) =>
    route.fulfill({ json: { login: 'fixture', models: [] } })
  )
  await page.route('**/api/delivery/' + project.id, (route) => route.fulfill({ json: state }))
  let amend: Record<string, unknown> | undefined
  await page.route('**/api/delivery/amend', async (route) => {
    amend = route.request().postDataJSON()
    state.version++
    await route.fulfill({ json: state })
  })

  await page.goto('/#' + project.id)
  await page.getByRole('button', { name: 'Project visibility' }).click()
  const inspector = page.getByRole('region', { name: 'Project workspace inspector' })
  await expect(inspector).toBeInViewport({ ratio: 0.85 })
  await expect(inspector.getByRole('heading', { name: 'Add a settings panel' })).toBeVisible()
  await expect(inspector.getByText('Legacy standalone')).toHaveCount(0)
  await expect(inspector.getByText('R2', { exact: true }).first()).toBeVisible()
  await expect(inspector.getByText('Unmapped')).toHaveCount(0)
  await expect(inspector.getByText('Bearer [redacted]', { exact: false })).toBeVisible()
  await expect(inspector.getByText('Planned', { exact: true })).toHaveCount(2)
  await inspector.getByRole('button', { name: 'Compare previous' }).click()
  await expect(inspector.getByText('Previous plan · v1')).toBeVisible()
  await inspector.getByRole('button', { name: 'Request a plan revision' }).click()
  await inspector.getByLabel('What should change?').fill('Keep the focus ring visible.')
  await inspector.getByRole('button', { name: 'Revise this task and impacted dependents' }).click()
  await expect.poll(() => amend).toMatchObject({ itemId: current.id, note: 'Keep the focus ring visible.' })

  const download = page.waitForEvent('download')
  await inspector.getByRole('button', { name: 'Export Markdown' }).click()
  expect((await download).suggestedFilename()).toContain('plan.md')
  await inspector.getByRole('button', { name: 'Close project inspector' }).click()
  await page
    .getByRole('navigation', { name: 'Project views' })
    .getByRole('button', { name: /Work plan/ })
    .click()
  await page.getByRole('button', { name: 'Project visibility' }).click()
  await page.setViewportSize({ width: 390, height: 844 })
  await expect(inspector).toBeInViewport({ ratio: 0.85 })
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(390)
  const activity = inspector.locator('.activity-list li > div').first()
  for (const width of [320, 390, 768, 1024, 1440]) {
    await page.setViewportSize({ width, height: 844 })
    await expect.poll(() => activity.evaluate((el) => el.clientWidth)).toBeGreaterThan(190)
  }

  await inspector.getByRole('combobox').first().selectOption('')
  await expect(inspector.getByText('Legacy standalone').first()).toBeVisible()
  await expect(inspector.getByText(/Older review hidden/)).toBeVisible()
  await expect(inspector.getByText(/all passed/)).toHaveCount(0)
  await expect(inspector.locator('.activity-list')).toHaveCount(0)
  await inspector.getByText('Verification evidence', { exact: true }).click()
  await expect(inspector.locator('.hljs-addition')).toContainText('const count')
  const file = page.waitForEvent('download')
  await inspector.getByRole('button', { name: 'Download code' }).click()
  expect((await file).suggestedFilename()).toBe('snippet-diff.txt')
})
