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

test('Settings shows imports and checks without writing preferences, chat owns switches', async ({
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
        models: [{ id: 'demo-model', name: 'Demo model', vision: true, efforts: [] }],
        skillCards: [
          {
            name: 'Guide',
            source: 'Local',
            description: 'Read the guide',
            content: '**Guide preview**',
            enabled: true
          }
        ],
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
            status: 'Not checked',
            transport: 'Remote',
            eligible: true
          },
          {
            id: 'tool:grep',
            name: 'grep',
            eligible: true,
            group: 'Copilot',
            source: 'Copilot runtime',
            description: 'Find matches'
          },
          {
            id: 'tool:edit',
            name: 'edit',
            eligible: false,
            group: 'Copilot',
            source: 'Copilot runtime',
            reason: 'Cloud only'
          }
        ]
      }
    })
  )
  let writes = 0
  let checks = 0
  let prefs = { enabledTools: ['tool:grep', 'mcp:fixture'], autoAllowEligibleReads: true }
  await page.route('**/api/delivery/tools/preferences*', (r) => {
    if (r.request().method() === 'POST') {
      writes++
      prefs = r.request().postDataJSON()
    }
    return r.fulfill({ json: prefs })
  })
  await page.route('**/api/delivery/tools/test', (r) => {
    checks++
    return r.fulfill({ json: { status: 'Sign-in required', authentication: 'Sign-in required', tools: [] } })
  })
  await page.goto('/#Settings')
  const inventory = page.locator('.inventory')
  const category = (name: string) => inventory.getByRole('button', { name, exact: true })
  const readOnly = async () => {
    await expect(inventory.locator('details,select,input[type=checkbox],input[type=radio]')).toHaveCount(0)
    await fits(page, '.inventory')
  }
  await expect(inventory.getByText('Not checked')).toBeVisible()
  await readOnly()
  expect(checks).toBe(0)
  await inventory.getByRole('button', { name: /^Test server/ }).click()
  await expect(inventory.locator('.inventory-status')).toHaveText('Sign-in required')
  await expect(category('Sign in again')).toBeVisible()
  await category('Tools').click()
  await expect(inventory.getByText('Available in chat')).toBeVisible()
  await expect(inventory.getByText('Workflow managed')).toBeVisible()
  await readOnly()
  await inventory.getByRole('searchbox').fill('nothing-matches')
  await expect(inventory.getByText('No matches found.')).toBeVisible()
  await category('Skills').click()
  await readOnly()
  await category('View Guide').click()
  await expect(page.getByRole('dialog').locator('strong')).toHaveText('Guide preview')
  await page.keyboard.press('Escape')
  await category('Models').click()
  await expect(inventory.getByText('Demo model')).toBeVisible()
  await readOnly()
  expect(writes).toBe(0)
  await page.getByRole('button', { name: 'Use dark theme' }).click()
  await page.goto('/#' + project.id)
  await page.getByRole('button', { name: 'Configure tools' }).click()
  await expect(page.getByRole('dialog').locator('.tool-picker__item')).toHaveCount(2)
  const grep = page.getByRole('checkbox', { name: /grep/ })
  await expect(grep).toBeChecked()
  await grep.click()
  await expect(grep).not.toBeChecked()
  expect(writes).toBe(1)
  expect(prefs.enabledTools).toEqual(['mcp:fixture'])
  await fits(page, 'dialog[open]')
  await page.getByRole('searchbox').fill('nothing-matches')
  await expect(page.getByText('No matching tools or servers.')).toBeVisible()
  await page.keyboard.press('Escape')
  await expect(page.getByRole('searchbox')).toHaveValue('')
  await page.keyboard.press('Escape')
  await expect(page.getByRole('dialog')).toHaveCount(0)
  await page.goto('/#Settings')
  await category('Tools').click()
  await expect(inventory.getByText('Off in chat')).toBeVisible()
  await readOnly()
  expect(writes).toBe(1)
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
