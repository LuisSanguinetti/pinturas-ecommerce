import Link from 'next/link';
import { notFound } from 'next/navigation';
import type { Metadata } from 'next';
import { getSectionBySlug, getCategories, getBrands, getProducts } from '../lib/api';
import { ProductCard } from '../components/ProductCard';
import { Pager } from '../components/Pager';

type Params = { section: string };
type Search = { [key: string]: string | string[] | undefined };

export async function generateMetadata({ params }: { params: Promise<Params> }): Promise<Metadata> {
  const { section: slug } = await params;
  const section = await getSectionBySlug(slug);
  if (!section) {
    return { title: 'Sección no encontrada' };
  }
  return {
    title: `${section.name}`,
    description: `Productos de la sección ${section.name} — PinturasUY, Montevideo.`,
  };
}

// Build a section URL preserving whichever of category/brand/page are set.
function sectionHref(slug: string, opts: { category?: string; brand?: string; page?: number }): string {
  const u = new URLSearchParams();
  if (opts.category) u.set('category', opts.category);
  if (opts.brand) u.set('brand', opts.brand);
  if (opts.page && opts.page > 1) u.set('page', String(opts.page));
  const qs = u.toString();
  return `/${slug}${qs ? `?${qs}` : ''}`;
}

export default async function SectionPage({
  params,
  searchParams,
}: {
  params: Promise<Params>;
  searchParams: Promise<Search>;
}) {
  const { section: slug } = await params;
  const { category, brand: brandParam, page: pageParam } = await searchParams;
  const categoryId = typeof category === 'string' ? category : undefined;
  const brand = typeof brandParam === 'string' ? brandParam : undefined;
  const page = Number(typeof pageParam === 'string' ? pageParam : '1') || 1;

  const section = await getSectionBySlug(slug);
  if (!section) {
    notFound();
  }

  const [categories, brands, products] = await Promise.all([
    getCategories(section.id),
    getBrands(),
    getProducts({ sectionId: section.id, categoryId, brandId: brand, page, pageSize: 24 }),
  ]);

  const activeBrand = brands.find((b) => b.id === brand) ?? null;

  return (
    <div className="flex flex-col gap-6">
      <div>
        <h1 className="text-2xl font-bold text-zinc-900">{section.name}</h1>
        <p className="text-sm text-zinc-500">
          {products.total} producto(s)
          {activeBrand && <> · marca <span className="font-medium text-zinc-700">{activeBrand.name}</span></>}
        </p>
      </div>

      <div className="flex flex-col gap-3">
        {categories.length > 0 && (
          <nav className="flex flex-wrap gap-2">
            <Link
              href={sectionHref(slug, { brand })}
              className={`rounded-full border px-3 py-1 text-sm ${
                !categoryId ? 'border-blue-600 bg-blue-600 text-white' : 'border-zinc-300 bg-white text-zinc-700'
              }`}
            >
              Todas
            </Link>
            {categories.map((c) => (
              <Link
                key={c.id}
                href={sectionHref(slug, { category: c.id, brand })}
                className={`rounded-full border px-3 py-1 text-sm ${
                  categoryId === c.id ? 'border-blue-600 bg-blue-600 text-white' : 'border-zinc-300 bg-white text-zinc-700'
                }`}
              >
                {c.name}
              </Link>
            ))}
          </nav>
        )}

        {/* Brand filter — a plain GET form so it works without client JS, keeping the category. */}
        <form action={`/${slug}`} className="flex flex-wrap items-end gap-3">
          {categoryId && <input type="hidden" name="category" value={categoryId} />}
          <label className="flex flex-col text-sm text-zinc-600">
            Marca
            <select
              name="brand"
              defaultValue={brand ?? ''}
              className="mt-1 rounded-md border border-zinc-300 bg-white px-3 py-1.5 text-sm"
            >
              <option value="">Todas las marcas</option>
              {brands.map((b) => (
                <option key={b.id} value={b.id}>
                  {b.name}
                </option>
              ))}
            </select>
          </label>
          <button
            type="submit"
            className="rounded-md bg-blue-600 px-4 py-1.5 text-sm font-medium text-white hover:bg-blue-700"
          >
            Filtrar
          </button>
          {brand && (
            <Link href={sectionHref(slug, { category: categoryId })} className="px-2 py-1.5 text-sm text-zinc-500 hover:text-zinc-800">
              Quitar marca
            </Link>
          )}
        </form>
      </div>

      {products.items.length === 0 ? (
        <p className="text-zinc-500">No hay productos con esos filtros.</p>
      ) : (
        <>
          <div className="grid grid-cols-2 gap-4 sm:grid-cols-3 lg:grid-cols-4">
            {products.items.map((p) => (
              <ProductCard key={p.id} product={p} />
            ))}
          </div>
          <Pager
            page={products.page}
            pageSize={products.pageSize}
            total={products.total}
            makeHref={(p) => sectionHref(slug, { category: categoryId, brand, page: p })}
          />
        </>
      )}
    </div>
  );
}
