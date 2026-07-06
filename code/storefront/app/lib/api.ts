import type { Brand, Cart, Category, Paged, Product, Section, Variant } from './types';

// Base URL of the .NET backend. Override with NEXT_PUBLIC_API_BASE_URL.
export const API_BASE_URL =
  process.env.NEXT_PUBLIC_API_BASE_URL ?? 'http://localhost:5301/api';

// Next 16 does not cache fetch by default, so these run fresh at request time (good
// for a catalog that admins edit). Returns null on 404 so pages can render notFound().
async function getJson<T>(path: string): Promise<T | null> {
  const res = await fetch(`${API_BASE_URL}${path}`, { headers: { Accept: 'application/json' } });
  if (res.status === 404) {
    return null;
  }
  if (!res.ok) {
    throw new Error(`API ${path} failed: ${res.status}`);
  }
  return (await res.json()) as T;
}

// Resilient: the layout uses this on every page, so a momentarily-unavailable API
// should degrade to an empty nav rather than crash the whole site.
export const getSections = () =>
  getJson<Section[]>('/sections')
    .then((s) => s ?? [])
    .catch(() => [] as Section[]);

export const getSectionBySlug = async (slug: string): Promise<Section | null> => {
  const sections = await getSections();
  return sections.find((s) => s.slug === slug) ?? null;
};

export const getBrands = () => getJson<Brand[]>('/brands').then((b) => b ?? []);

export const getCategories = (sectionId?: string) =>
  getJson<Category[]>(`/categories${sectionId ? `?sectionId=${sectionId}` : ''}`).then((c) => c ?? []);

export function getProducts(opts: {
  sectionId?: string;
  categoryId?: string;
  q?: string;
  page?: number;
  pageSize?: number;
} = {}): Promise<Paged<Product>> {
  const params = new URLSearchParams();
  if (opts.sectionId) params.set('sectionId', opts.sectionId);
  if (opts.categoryId) params.set('categoryId', opts.categoryId);
  if (opts.q) params.set('q', opts.q);
  params.set('page', String(opts.page ?? 1));
  params.set('pageSize', String(opts.pageSize ?? 24));
  return getJson<Paged<Product>>(`/products?${params.toString()}`).then(
    (p) => p ?? { items: [], page: 1, pageSize: 24, total: 0 },
  );
}

export const getProduct = (id: string) => getJson<Product>(`/products/${id}`);

export const getVariants = (productId: string) =>
  getJson<Variant[]>(`/products/${productId}/variants`).then((v) => v ?? []);

// Effective unit price for a variant (override wins over the product base price).
export function variantPrice(product: Product, variant: Variant): number {
  return variant.priceOverride ?? product.basePrice;
}

export type { Cart };
