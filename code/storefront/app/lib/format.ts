// Uruguayan peso formatting for display.
const formatter = new Intl.NumberFormat('es-UY', {
  style: 'currency',
  currency: 'UYU',
  minimumFractionDigits: 2,
});

export function formatPrice(amount: number): string {
  return formatter.format(amount);
}
