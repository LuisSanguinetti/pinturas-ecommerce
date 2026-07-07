'use client';

import { useState } from 'react';
import { useRouter } from 'next/navigation';
import type { Product, Variant } from '../lib/types';
import { formatPrice } from '../lib/format';
import { useStore } from '../providers/StoreProvider';

export function AddToCart({ product, variants }: { product: Product; variants: Variant[] }) {
  const { addToCart } = useStore();
  const router = useRouter();
  // Default to the first variant that's actually purchasable.
  const [variantId, setVariantId] = useState(
    (variants.find((v) => v.inStock !== false) ?? variants[0])?.id ?? '',
  );
  const [quantity, setQuantity] = useState(1);
  const [status, setStatus] = useState<'idle' | 'adding' | 'added' | 'error'>('idle');
  const [error, setError] = useState<string | null>(null);

  if (variants.length === 0) {
    return <p className="text-sm text-zinc-500">Este producto todavía no tiene presentaciones disponibles.</p>;
  }

  const selected = variants.find((v) => v.id === variantId) ?? variants[0];
  const price = selected.priceOverride ?? product.basePrice;
  const outOfStock = selected.inStock === false;

  async function add() {
    setStatus('adding');
    setError(null);
    try {
      await addToCart(variantId, quantity);
      setStatus('added');
      setTimeout(() => setStatus('idle'), 2500);
    } catch (e) {
      setError(e instanceof Error ? e.message : 'No se pudo agregar al carrito.');
      setStatus('error');
    }
  }

  return (
    <div className="flex flex-col gap-4">
      <div className="text-3xl font-bold text-zinc-900">{formatPrice(price)}</div>

      <div className="flex flex-col gap-1">
        <label className="text-sm font-medium text-zinc-600">Presentación</label>
        <select
          value={variantId}
          onChange={(e) => setVariantId(e.target.value)}
          className="rounded-md border border-zinc-300 bg-white px-3 py-2"
        >
          {variants.map((v) => (
            <option key={v.id} value={v.id}>
              {v.color} · {v.sizeLiters} L ({v.sku}){v.inStock === false ? ' — sin stock' : ''}
            </option>
          ))}
        </select>
      </div>

      <div className="flex items-end gap-3">
        <div className="flex flex-col gap-1">
          <label className="text-sm font-medium text-zinc-600">Cantidad</label>
          <input
            type="number"
            min={1}
            value={quantity}
            onChange={(e) => setQuantity(Math.max(1, Number(e.target.value)))}
            className="w-24 rounded-md border border-zinc-300 bg-white px-3 py-2"
          />
        </div>
        <button
          onClick={add}
          disabled={status === 'adding' || outOfStock}
          className="rounded-md bg-blue-600 px-6 py-2.5 font-medium text-white hover:bg-blue-700 disabled:opacity-50"
        >
          {outOfStock ? 'Sin stock' : status === 'adding' ? 'Agregando…' : 'Agregar al carrito'}
        </button>
      </div>

      {outOfStock && (
        <p className="text-sm text-zinc-500">Esta presentación está agotada — elegí otra si hay disponibles.</p>
      )}

      {status === 'added' && (
        <button onClick={() => router.push('/cart')} className="text-sm font-medium text-green-700">
          ✓ Agregado — ir al carrito
        </button>
      )}
      {error && <p className="text-sm text-red-600">{error}</p>}
    </div>
  );
}
