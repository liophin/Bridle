import { expect, test } from '@playwright/test';

const email = process.env.E2E_ADMIN_EMAIL ?? 'admin@example.com';
const password = process.env.E2E_ADMIN_PASSWORD ?? 'ChangeMe123!';

test('an administrator signs in, writes a note, finds it and deletes it', async ({ page }) => {
  const title = `E2E note ${Date.now()}`;

  await page.goto('/notes');
  await expect(page).toHaveURL(/\/login$/);
  await page.getByLabel('Email').fill(email);
  await page.getByLabel('Password').fill(password);
  await page.getByRole('button', { name: 'Sign in' }).click();
  await expect(page.getByRole('heading', { name: 'Notes', level: 1 })).toBeVisible();

  await page.getByRole('button', { name: 'New note' }).click();
  await page.getByLabel('Title').fill(title);
  await page.getByLabel('Content').fill('Written by the smoke test.');
  await page.getByRole('button', { name: 'Create note' }).click();
  await expect(page.getByRole('heading', { name: title })).toBeVisible();

  await page.getByRole('searchbox', { name: 'Search notes' }).fill(title);
  await expect(page).toHaveURL(/q=/);
  await expect(page.getByRole('heading', { level: 2 })).toHaveText([title]);

  await page.reload();
  await expect(page.getByRole('heading', { name: title })).toBeVisible();

  await page.getByRole('button', { name: `Delete ${title}` }).click();
  await page.getByRole('button', { name: 'Delete', exact: true }).click();
  await expect(page.getByText('No notes match')).toBeVisible();
});
