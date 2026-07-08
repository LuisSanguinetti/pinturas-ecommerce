import Link from 'next/link';
import type { Product } from '../lib/types';
import { formatPrice } from '../lib/format';

export function ProductCard({ product }: { product: Product }) {
  const price = product.minPrice ?? product.basePrice;
  const hasPromo = product.promoPrice != null && product.promoPrice < price;
  const prefix = product.minPrice != null && product.minPrice !== product.basePrice ? 'desde ' : '';
  const percentOff = hasPromo ? Math.round((1 - (product.promoPrice as number) / price) * 100) : 0;

  return (
    <Link
      href={`/product/${product.id}`}
      className="group flex flex-col overflow-hidden rounded-lg border border-zinc-200 bg-white transition hover:shadow-md"
    >
      <div className="relative aspect-square w-full overflow-hidden bg-zinc-100">
        {hasPromo && (
          <span className="absolute left-2 top-2 z-10 rounded-full bg-red-600 px-2 py-0.5 text-xs font-semibold text-white shadow">
            -{percentOff}%
          </span>
        )}
        {product.imageUrl ? (
          <img
            src={product.imageUrl}
            alt={product.name}
            className="h-full w-full object-cover transition group-hover:scale-105"
          />
        ) : (
          <div className="flex h-full w-full items-center justify-center text-zinc-300">
            <span className="text-4xl">🎨</span>
          </div>
        )}
      </div>
      <div className="flex flex-1 flex-col gap-1 p-3">
        <span className="text-xs uppercase tracking-wide text-zinc-400">{product.code}</span>
        <h3 className="line-clamp-2 flex-1 text-sm font-medium text-zinc-800">{product.name}</h3>
        {hasPromo ? (
          <div className="flex flex-col gap-0.5">
            <div className="flex items-baseline gap-2">
              <span className="text-sm text-zinc-400 line-through">{`${prefix}${formatPrice(price)}`}</span>
            </div>
            <div className="flex items-baseline gap-2">
              <span className="text-base font-semibold text-red-600">
                {`${prefix}${formatPrice(product.promoPrice as number)}`}
              </span>
            </div>
            {product.promoName && (
              <span className="text-xs font-medium text-red-600">{product.promoName}</span>
            )}
          </div>
        ) : (
          <span className="text-base font-semibold text-zinc-900">
            {`${prefix}${formatPrice(price)}`}
          </span>
        )}
      </div>
    </Link>
  );
}
