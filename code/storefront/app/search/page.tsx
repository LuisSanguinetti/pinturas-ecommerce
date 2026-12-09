import type { Metadata } from 'next';
import { getBrands, getProducts } from '../lib/api';
import { ProductCard } from '../components/ProductCard';
import { Pager } from '../components/Pager';

type Search = { [key: string]: string | string[] | undefined };

export const metadata: Metadata = { title: 'Buscar' };

export default async function SearchPage({ searchParams }: { searchParams: Promise<Search> }) {
  const params = await searchParams;
  const q = typeof params.q === 'string' ? params.q : '';
  const brand = typeof params.brand === 'string' ? params.brand : '';
  const page = Number(typeof params.page === 'string' ? params.page : '1') || 1;

  const brands = await getBrands();
  const activeBrand = brands.find((b) => b.id === brand) ?? null;

  // Search when there's a text query OR a brand filter (browse by brand alone).
  const shouldSearch = q !== '' || brand !== '';
  const results = shouldSearch
    ? await getProducts({ q: q || undefined, brandId: brand || undefined, page, pageSize: 24 })
    : null;

  // Preserve q + brand across pagination.
  const hrefFor = (p: number) => {
    const u = new URLSearchParams();
    if (q) u.set('q', q);
    if (brand) u.set('brand', brand);
    u.set('page', String(p));
    return `/search?${u.toString()}`;
  };

  return (
    <div className="flex flex-col gap-6">
      <div>
        <h1 className="text-2xl font-bold text-zinc-900">Buscar</h1>
        {shouldSearch && (
          <p className="text-sm text-zinc-500">
            {results?.total ?? 0} resultado(s)
            {q && <> para “{q}”</>}
            {activeBrand && <> · marca <span className="font-medium text-zinc-700">{activeBrand.name}</span></>}
          </p>
        )}
      </div>

      {/* Filters — a plain GET form so it works without client JS. */}
      <form action="/search" className="flex flex-wrap items-end gap-3 rounded-lg border border-zinc-200 bg-white p-3">
        <label className="flex flex-1 flex-col text-sm text-zinc-600 sm:max-w-xs">
          Buscar
          <input
            type="search"
            name="q"
            defaultValue={q}
            placeholder="Nombre del producto…"
            className="mt-1 rounded-md border border-zinc-300 bg-white px-3 py-1.5 text-sm"
          />
        </label>
        <label className="flex flex-col text-sm text-zinc-600">
          Marca
          <select
            name="brand"
            defaultValue={brand}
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
        {(q || brand) && (
          <a href="/search" className="px-2 py-1.5 text-sm text-zinc-500 hover:text-zinc-800">
            Limpiar
          </a>
        )}
      </form>

      {!shouldSearch && (
        <p className="text-zinc-500">Buscá por nombre o elegí una marca para ver productos.</p>
      )}

      {results && results.items.length === 0 && (
        <p className="text-zinc-500">No encontramos productos con esos filtros.</p>
      )}

      {results && results.items.length > 0 && (
        <>
          <div className="grid grid-cols-2 gap-4 sm:grid-cols-3 lg:grid-cols-4">
            {results.items.map((p) => (
              <ProductCard key={p.id} product={p} />
            ))}
          </div>
          <Pager page={results.page} pageSize={results.pageSize} total={results.total} makeHref={hrefFor} />
        </>
      )}
    </div>
  );
}
