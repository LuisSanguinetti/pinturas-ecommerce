import type { MetadataRoute } from 'next';
import { getProducts, getSections } from './lib/api';

const SITE_URL = process.env.NEXT_PUBLIC_SITE_URL ?? 'http://localhost:3000';

// Product/section catalog sitemap for SEO (crawlability is a hard requirement).
export default async function sitemap(): Promise<MetadataRoute.Sitemap> {
  try {
    const [sections, products] = await Promise.all([
      getSections(),
      getProducts({ pageSize: 100 }),
    ]);

    return [
      { url: SITE_URL, changeFrequency: 'daily', priority: 1 },
      ...sections.map((s) => ({
        url: `${SITE_URL}/${s.slug}`,
        changeFrequency: 'daily' as const,
        priority: 0.8,
      })),
      ...products.items.map((p) => ({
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
