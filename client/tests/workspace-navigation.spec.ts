import { expect, test } from '@playwright/test'

test('resume a project and keep the draft while changing layout', async ({ page, request }) => {
  const result = await request.post('/api/projects', {
    data: { repository: 'demo/navigation', goal: 'Exercise navigation' }
  })
  expect(result.status()).toBe(201)
  const { id } = await result.json()
  await page.route('**/api/delivery/runtime?*', (r) => r.fulfill({ json: { login: 'fixture', models: [] } }))
  const button = (name: string) => page.getByRole('button', { name, exact: true })
  const draft = page.getByLabel('Project message')
  await page.goto('/#' + id)
  await expect(page.getByRole('region', { name: 'Workflow' })).toBeVisible()
  await button('Collapse sidebar').click()
  await button('Workflow').click()
  await page.reload()
  await expect(button('Expand sidebar')).toBeVisible()
  await expect(button('Workflow')).toHaveAttribute('aria-expanded', 'false')
  await button('Workflow').click()
  await button('Expand sidebar').click()
  await draft.fill('Keep this unsent')
  await page.getByRole('link', { name: 'Home', exact: true }).click()
  await page.getByRole('link', { name: /Resume demo\/navigation/ }).click()
  await expect(draft).toHaveValue('Keep this unsent')
  await page.setViewportSize({ width: 390, height: 844 })
  await button('Menu').click()
  const drawer = page.getByRole('dialog', { name: 'Navigation' })
  await expect(drawer.getByRole('link', { name: 'Settings' })).toBeVisible()
  await page.keyboard.press('Escape')
  await expect(button('Menu')).toBeFocused()
  await button('Workflow').click()
  const workflow = page.getByRole('dialog', { name: 'Project workflow' })
  await expect(workflow).toContainText('Exercise navigation')
  await page.keyboard.press('Escape')
  await expect(button('Workflow')).toBeFocused()
  await expect(draft).toHaveValue('Keep this unsent')
  await button('Menu').click()
  await drawer.getByRole('link', { name: 'Inbox', exact: true }).click()
  await expect(drawer).toHaveCount(0)
  await expect(page.getByRole('link', { name: 'Needs you' })).toHaveAttribute('aria-current', 'page')
  await page.goto('/#Improvements')
  await expect(page.getByRole('link', { name: /Improvements/ })).toHaveAttribute('aria-current', 'page')
  await expect(page.getByRole('heading', { name: 'Workflow suggestions' })).toBeVisible()
})

test('workspace totals open filtered views and narrow layouts reflow in both themes', async ({ page }) => {
  await page.goto('/#Home')
  await page.getByRole('link', { name: /In progress/ }).click()
  await expect(page.getByRole('link', { name: 'Running' })).toHaveAttribute('aria-current', 'page')
  await page.getByRole('link', { name: 'Home', exact: true }).click()
  await page.getByRole('link', { name: /^Accepted/ }).click()
  await expect(page.getByRole('link', { name: 'Accepted', exact: true })).toHaveAttribute(
    'aria-current',
    'page'
  )
  for (const theme of ['light', 'dark']) {
    if (theme === 'dark') await page.getByRole('button', { name: 'Use dark theme' }).click()
    for (const [route, selector] of [
      ['Home', '.list'],
      ['Activity', '.filters'],
      ['Inbox', '.decisions-list'],
      ['Analytics', '.summary-grid'],
      ['Agents', '.agent-controls']
    ]) {
      await page.goto('/#' + route)
      await expect(page.locator(selector)).toBeVisible()
      for (const width of [320, 390, 768, 1024, 1440]) {
        await page.setViewportSize({ width, height: 800 })
        await expect(
          page.getByRole('button', { name: width <= 880 ? 'Menu' : 'Collapse sidebar', exact: true })
        ).toBeVisible()
        await expect
          .poll(() => page.evaluate(() => document.documentElement.scrollWidth), {
            message: route + ' at ' + width + 'px in ' + theme
          })
          .toBeLessThanOrEqual(width)
      }
    }
  }
})
