import Link from 'next/link';
import type { Product } from '../lib/types';
import { formatPrice } from '../lib/format';

export function ProductCard({ product }: { product: Product }) {
  return (
    <Link
      href={`/product/${product.id}`}
      className="group flex flex-col overflow-hidden rounded-lg border border-zinc-200 bg-white transition hover:shadow-md"
    >
      <div className="aspect-square w-full overflow-hidden bg-zinc-100">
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
        <span className="text-base font-semibold text-zinc-900">
          {product.minPrice != null && product.minPrice !== product.basePrice
            ? `desde ${formatPrice(product.minPrice)}`
            : formatPrice(product.minPrice ?? product.basePrice)}
        </span>
      </div>
    </Link>
  );
}
