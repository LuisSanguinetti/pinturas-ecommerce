import type { MetadataRoute } from 'next';

const SITE_URL = process.env.NEXT_PUBLIC_SITE_URL ?? 'http://localhost:3000';

export default function robots(): MetadataRoute.Robots {
  return {
    rules: {
      userAgent: '*',
      allow: '/',
      // Cart/checkout/account are user-specific — no SEO value.
      disallow: ['/cart', '/checkout', '/account/'],
    },
    sitemap: `${SITE_URL}/sitemap.xml`,
  };
}
