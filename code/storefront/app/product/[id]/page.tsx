import { notFound } from 'next/navigation';
import type { Metadata } from 'next';
import { getProduct, getVariants } from '../../lib/api';
import { AddToCart } from '../../components/AddToCart';
import { formatPrice } from '../../lib/format';

type Params = { id: string };

export async function generateMetadata({ params }: { params: Promise<Params> }): Promise<Metadata> {
  const { id } = await params;
  const product = await getProduct(id);
  if (!product) {
    return { title: 'Producto no encontrado' };
  }
  return {
    title: product.name,
    description: product.description ?? `${product.name} — PinturasUY, Montevideo.`,
    openGraph: {
      title: product.name,
      description: product.description ?? undefined,
      images: product.imageUrl ? [product.imageUrl] : undefined,
    },
  };
}

export default async function ProductPage({ params }: { params: Promise<Params> }) {
  const { id } = await params;
  const product = await getProduct(id);
  if (!product) {
    notFound();
  }

  const variants = await getVariants(product.id);

  // Product structured data for rich search results.
  const prices = variants.map((v) => v.priceOverride ?? product.basePrice);
  const jsonLd = {
    '@context': 'https://schema.org',
    '@type': 'Product',
    name: product.name,
    sku: product.code,
    description: product.description ?? undefined,
    image: product.imageUrl ?? undefined,
    offers: {
      '@type': 'Offer',
      priceCurrency: 'UYU',
      price: prices.length > 0 ? Math.min(...prices) : product.basePrice,
      availability: variants.some((v) => v.inStock !== false)
        ? 'https://schema.org/InStock'
        : 'https://schema.org/OutOfStock',
    },
  };

  return (
    <div className="grid gap-8 md:grid-cols-2">
      {/* Escape "<" so catalog text can never close the script tag (XSS). */}
      <script
        type="application/ld+json"
        dangerouslySetInnerHTML={{ __html: JSON.stringify(jsonLd).replace(/</g, '\\u003c') }}
      />
      <div className="aspect-square overflow-hidden rounded-xl border border-zinc-200 bg-white">
        {product.imageUrl ? (
          <img src={product.imageUrl} alt={product.name} className="h-full w-full object-cover" />
        ) : (
          <div className="flex h-full w-full items-center justify-center text-7xl text-zinc-200">🎨</div>
        )}
      </div>

      <div className="flex flex-col gap-4">
        <span className="text-xs uppercase tracking-wide text-zinc-400">{product.code}</span>
        <h1 className="text-2xl font-bold text-zinc-900">{product.name}</h1>
        {product.description && <p className="text-zinc-600">{product.description}</p>}

        {(() => {
          const price = product.minPrice ?? product.basePrice;
          const hasPromo = product.promoPrice != null && product.promoPrice < price;
          if (!hasPromo) {
            return <span className="text-2xl font-bold text-zinc-900">desde {formatPrice(price)}</span>;
          }
          const promo = product.promoPrice as number;
          const percentOff = Math.round((1 - promo / price) * 100);
          return (
            <div className="flex flex-col gap-1">
              <div className="flex items-center gap-2">
                <span className="rounded-full bg-red-600 px-2 py-0.5 text-xs font-semibold text-white">
                  -{percentOff}%
                </span>
                {product.promoName && (
                  <span className="text-sm font-medium text-red-600">{product.promoName}</span>
                )}
              </div>
              <div className="flex items-baseline gap-2">
                <span className="text-lg text-zinc-400 line-through">desde {formatPrice(price)}</span>
                <span className="text-2xl font-bold text-red-600">desde {formatPrice(promo)}</span>
              </div>
            </div>
          );
        })()}

        <div className="mt-2 border-t border-zinc-200 pt-4">
          <AddToCart product={product} variants={variants} />
        </div>
      </div>
    </div>
  );
}
