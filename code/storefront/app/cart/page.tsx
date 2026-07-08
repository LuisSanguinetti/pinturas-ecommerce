'use client';

import Link from 'next/link';
import { useStore } from '../providers/StoreProvider';
import { formatPrice } from '../lib/format';

export default function CartPage() {
  const { ready, cart, updateItem, removeItem } = useStore();

  if (!ready) {
    return <p className="text-zinc-500">Cargando carrito…</p>;
  }

  const items = cart?.items ?? [];
  const subtotal = items.reduce((sum, i) => sum + i.unitPrice * i.quantity, 0);
  const discountTotal = items.reduce((sum, i) => sum + (i.lineDiscount ?? 0), 0);
  const afterDiscount = subtotal - discountTotal;

  if (items.length === 0) {
    return (
      <div className="flex flex-col items-start gap-4">
        <h1 className="text-2xl font-bold text-zinc-900">Tu carrito</h1>
        <p className="text-zinc-500">Tu carrito está vacío.</p>
        <Link href="/" className="font-medium text-blue-600 hover:text-blue-700">
          ← Seguir comprando
        </Link>
      </div>
    );
  }

  return (
    <div className="flex flex-col gap-6">
      <h1 className="text-2xl font-bold text-zinc-900">Tu carrito</h1>

      <div className="flex flex-col gap-3">
        {items.map((item) => (
          <div key={item.id} className="flex items-center gap-4 rounded-lg border border-zinc-200 bg-white p-3">
            <div className="h-16 w-16 flex-shrink-0 overflow-hidden rounded bg-zinc-100">
              {item.imageUrl ? (
                <img src={item.imageUrl} alt={item.productName} className="h-full w-full object-cover" />
              ) : (
                <div className="flex h-full w-full items-center justify-center text-2xl text-zinc-300">🎨</div>
              )}
            </div>

            <div className="min-w-0 flex-1">
              <Link href={`/product/${item.productId}`} className="block truncate font-medium text-zinc-800 hover:text-blue-600">
                {item.productName}
              </Link>
              <p className="text-sm text-zinc-500">{item.variantLabel}</p>
              <p className="text-sm text-zinc-500">{formatPrice(item.unitPrice)} c/u</p>
            </div>

            <input
              type="number"
              min={1}
              value={item.quantity}
              onChange={(e) => updateItem(item.id, Math.max(1, Number(e.target.value)))}
              className="w-20 rounded-md border border-zinc-300 bg-white px-2 py-1.5"
            />

            <div className="w-28 text-right">
              {item.lineDiscount > 0 ? (
                <>
                  <div className="text-xs text-zinc-400 line-through">
                    {formatPrice(item.unitPrice * item.quantity)}
                  </div>
                  <div className="font-semibold text-red-600">
                    {formatPrice(item.unitPrice * item.quantity - item.lineDiscount)}
                  </div>
                </>
              ) : (
                <div className="font-semibold text-zinc-900">
                  {formatPrice(item.unitPrice * item.quantity)}
                </div>
              )}
            </div>

            <button onClick={() => removeItem(item.id)} className="text-sm text-red-600 hover:text-red-700">
              Quitar
            </button>
          </div>
        ))}
      </div>

      <div className="flex flex-col items-end gap-1 border-t border-zinc-200 pt-4">
        <div className="text-sm text-zinc-500">Subtotal: {formatPrice(subtotal)}</div>
        {discountTotal > 0 && (
          <div className="text-sm font-medium text-red-600">Descuento: −{formatPrice(discountTotal)}</div>
        )}
        <div className="mb-2 text-lg">
          Total: <span className="font-bold">{formatPrice(afterDiscount)}</span>
          <span className="ml-2 text-sm text-zinc-500">(impuestos calculados en el checkout)</span>
        </div>
        <Link
          href="/checkout"
          className="rounded-md bg-blue-600 px-6 py-2.5 font-medium text-white hover:bg-blue-700"
        >
          Ir a pagar →
        </Link>
      </div>
    </div>
  );
}
