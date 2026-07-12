import type { MetadataRoute } from 'next';
import { getProducts, getSections } from './lib/api';
import type { Product } from './lib/types';

const SITE_URL = process.env.NEXT_PUBLIC_SITE_URL ?? 'http://localhost:3000';

// Product/section catalog sitemap for SEO (crawlability is a hard requirement).
export default async function sitemap(): Promise<MetadataRoute.Sitemap> {
  try {
    // Page through the whole catalog — a single page (max 100) would silently drop
    // the rest of the products from search indexing once the catalog grows.
    const sections = await getSections();
    const pageSize = 100;
    const allProducts: Product[] = [];
    for (let page = 1; ; page++) {
      const batch = await getProducts({ page, pageSize });
      allProducts.push(...batch.items);
      if (allProducts.length >= batch.total || batch.items.length === 0) break;
    }

    return [
      { url: SITE_URL, changeFrequency: 'daily', priority: 1 },
      ...sections.map((s) => ({
        url: `${SITE_URL}/${s.slug}`,
        changeFrequency: 'daily' as const,
        priority: 0.8,
      })),
      ...allProducts.map((p) => ({
        url: `${SITE_URL}/product/${p.id}`,
        changeFrequency: 'weekly' as const,
        priority: 0.6,
      })),
    ];
  } catch {
    // API unavailable — still serve the root so the sitemap never 500s.
    return [{ url: SITE_URL, changeFrequency: 'daily', priority: 1 }];
  }
}
