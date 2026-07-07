import { expect, test } from '@playwright/test';

test('browse, add to cart, and place checkout order', async ({ page }) => {
  await page.goto('/');

  await expect(page.getByRole('heading', { name: /destacados/i })).toBeVisible();
  await page.getByRole('link', { name: /pintura latex blanca/i }).click();

  await expect(page.getByRole('heading', { name: 'Pintura Latex Blanca' })).toBeVisible();
  await page.waitForFunction(() => window.localStorage.getItem('sf.cartToken') !== null);
  await page.getByRole('button', { name: /agregar al carrito/i }).click();
  await page.getByRole('button', { name: /ir al carrito/i }).click();

  await expect(page.getByRole('heading', { name: /tu carrito/i })).toBeVisible();
  await expect(page.getByText('Pintura Latex Blanca')).toBeVisible();
  await page.getByRole('link', { name: /ir a pagar/i }).click();

  await page.getByRole('button', { name: /no tenés cuenta/i }).click();
  await page.getByLabel('Nombre').fill('Comprador Test');
  await page.getByLabel('Email').fill('comprador@test.com');
  await page.getByLabel('Contraseña', { exact: true }).fill('Sup3rSecret!');
  await page.getByLabel('Repetir contraseña').fill('Sup3rSecret!');
  await page.getByRole('button', { name: /registrarme/i }).click();

  await expect(page.getByText(/comprando como comprador@test.com/i)).toBeVisible();
  await page.getByLabel(/teléfono de contacto/i).fill('099 123 456');
  await page.getByRole('button', { name: /confirmar pedido/i }).click();

  await expect(page.getByRole('heading', { name: /pedido registrado/i })).toBeVisible();
});
