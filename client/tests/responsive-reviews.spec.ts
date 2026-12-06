import { expect, test, type Page } from '@playwright/test'

const widths = [320, 390, 768, 1024, 1440]

async function fits(page: Page, selector: string) {
  for (const width of widths) {
    await page.setViewportSize({ width, height: 844 })
    const parent = page.locator(selector).first()
    await expect(parent).toBeVisible()
    const errors = await parent.evaluate((el) => {
      const policy = el.querySelector('.tool-picker__policy span')
      const header = el.querySelector('.tool-picker__heading')?.getBoundingClientRect()
      const search = el.querySelector('input[type=search]')?.getBoundingClientRect()
      return [
        document.documentElement.scrollWidth > window.innerWidth + 1,
        el.scrollWidth > el.clientWidth + 1,
        el.getBoundingClientRect().right > window.innerWidth + 1,
        !!policy && policy.getBoundingClientRect().width < 120,
        !!header &&
          !!search &&
          header.bottom > search.top &&
          header.top < search.bottom &&
          header.right > search.left &&
          header.left < search.right
      ]
    })
    expect(errors, selector + ' at ' + width).not.toContain(true)
  }
}

test('tool names, checkboxes and headings fit settings and the composer dialog', async ({
  page,
  request
}) => {
  const project = await (
    await request.post('/api/projects', {
      data: { repository: 'demo/responsive', goal: 'Tool layout', account: 'fixture' }
    })
  ).json()
  await page.route('**/api/delivery/runtime*', (r) =>
    r.fulfill({
      json: {
        native: true,
        login: 'fixture',
        copilot: true,
        models: [],
        servers: [],
        skills: [],
        tools: [],
        plugins: []
      }
    })
  )
  await page.route('**/api/delivery/tools?*', (r) =>
    r.fulfill({
      json: {
        tools: [
          {
            id: 'mcp:fixture',
            name: 'server'.repeat(30),
            group: 'MCP servers',
            source: 'Local fixture',
            status: 'Discovered',
            eligible: true
          }
        ]
      }
    })
  )
  await page.route('**/api/delivery/tools/preferences*', (r) =>
    r.fulfill({ json: { enabledTools: [], autoAllowEligibleReads: true } })
  )
  await page.goto('/#Settings')
  await expect(page.locator('.tool-picker__item')).toHaveCount(1)
  await fits(page, '.tool-picker')
  await page.getByRole('button', { name: 'Use dark theme' }).click()
  await page.goto('/#' + project.id)
  await page.getByRole('button', { name: 'Configure tools' }).click()
  await expect(page.getByRole('dialog').locator('.tool-picker__item')).toHaveCount(1)
  await fits(page, 'dialog[open]')
  await page.getByRole('searchbox').fill('nothing-matches')
  await expect(page.getByText('No matching tools or servers.')).toBeVisible()
  await page.keyboard.press('Escape')
  await expect(page.getByRole('searchbox')).toHaveValue('')
  await page.keyboard.press('Escape')
  await expect(page.getByRole('dialog')).toHaveCount(0)
})

test('review streams before its verdict and displays cited source activity without a raw snapshot', async ({
  page
}) => {
  const date = new Date().toISOString()
  const run = {
    id: 'attempt',
    status: 'Running',
    queuedAt: date,
    startedAt: date,
    model: 'fixture',
    trigger: 'Manual',
    inputSnapshot: 'RAW_PAYLOAD',
    findingIds: [],
    timeline: [{ id: 'event1', kind: 'User', summary: '**Report** format', at: date }]
  }
  let done = false
  await page.route('**/api/agents/projects', (r) => r.fulfill({ json: [] }))
  await page.route('**/api/agents/runs', (r) =>
    r.fulfill({
      json: [
        {
          projectId: 'one',
          projectName: 'Example',
          requestTitle: 'Check the request',
          run: done
            ? {
                ...run,
                status: 'No findings',
                completedAt: date,
                assessment: {
                  checked: 'Decisions',
                  rationale: 'The answer was recorded.',
                  limitations: 'One request',
                  evidenceIds: ['event1']
                }
              }
            : run
        }
      ]
    })
  )
  await page.route('**/api/agents/activity', (r) =>
    r.fulfill({
      contentType: 'text/event-stream',
      body:
        'data: ' +
        JSON.stringify([
          {
            runId: 'attempt',
            characters: 125,
            steps: [{ id: 'step', at: date, summary: 'Receiving the assessment' }]
          }
        ]) +
        '\n\n'
    })
  )
  await page.goto('/#Agents/attempt')
  await expect(page.getByText('125 characters received')).toBeVisible()
  await expect(page.locator('.review-events')).toContainText('Receiving the assessment')
  done = true
  await page.getByRole('button', { name: 'Refresh' }).click()
  await expect(page.locator('.assessment')).toContainText('The answer was recorded.')
  await expect(page.locator('.source-events strong').filter({ hasText: 'Report' })).toBeVisible()
  await expect(page.locator('.source-events')).toContainText('Cited')
  await expect(page.locator('body')).not.toContainText('RAW_PAYLOAD')
  await fits(page, '.agents-page')
})
