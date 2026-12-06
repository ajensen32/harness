import { expect, test } from '@playwright/test'

test('review the exact pending Copilot action while a turn is in progress', async ({ page }) => {
  const id = '4425534a-0cda-4841-9324-31a265fc1ae2'
  await page.route('**/api/delivery/' + id, (route) =>
    route.fulfill({
      json: {
        project: { id, repository: 'example/permission', goal: 'Test permissions' },
        version: 0,
        board: { revision: 0, items: [], decisions: [], history: [], inbox: [] }
      }
    })
  )
  const requestId = '1225534a-0cda-4841-9324-31a265fc1ae2'
  let finish!: () => void
  const answered = new Promise<void>((resolve) => {
    finish = resolve
  })
  await page.route('**/api/delivery/chat', async (route) => {
    await answered
    await route.fulfill({ status: 409, json: { title: 'Synthetic turn complete' } })
  })
  await page.route('**/api/delivery/permissions/' + id, (route) =>
    route.fulfill({
      json: [
        {
          id: requestId,
          provider: 'copilot',
          operation: 'dotnet test',
          expiresAt: new Date(Date.now() + 60000).toISOString()
        }
      ]
    })
  )
  await page.route('**/api/delivery/permissions', async (route) => {
    expect(route.request().postDataJSON()).toEqual({ projectId: id, requestId, allow: false })
    await route.fulfill({ json: true })
    finish()
  })
  await page.route('**/api/delivery/runtime?*', (route) =>
    route.fulfill({
      json: {
        copilot: true,
        login: 'test',
        models: [{ id: 'claude-haiku-4.5', name: 'Fixture', vision: true, efforts: [] }],
        skills: []
      }
    })
  )
  await page.goto('/#' + id)
  await page.getByLabel('Chat mode').selectOption('Investigate')
  await page.getByLabel('Project message').fill('Check tests')
  await page.getByRole('button', { name: 'Send Investigate' }).click()
  await expect(page.getByText('dotnet test')).toBeVisible()
  await expect(page.getByRole('button', { name: 'Allow once' })).toBeEnabled()
  await page.getByRole('button', { name: 'Deny' }).click()
  await expect(page.getByText('Synthetic turn complete')).toBeVisible()
  await expect(page.getByText('dotnet test')).toHaveCount(0)
})
