import type { Metadata } from 'next';
import { getProducts } from '../lib/api';
import { ProductCard } from '../components/ProductCard';
import { Pager } from '../components/Pager';

type Search = { [key: string]: string | string[] | undefined };

export const metadata: Metadata = { title: 'Buscar' };

export default async function SearchPage({ searchParams }: { searchParams: Promise<Search> }) {
  const params = await searchParams;
  const q = typeof params.q === 'string' ? params.q : '';
  const page = Number(typeof params.page === 'string' ? params.page : '1') || 1;

  const results = q ? await getProducts({ q, page, pageSize: 24 }) : null;

  return (
    <div className="flex flex-col gap-6">
      <div>
        <h1 className="text-2xl font-bold text-zinc-900">Buscar</h1>
        {q && (
          <p className="text-sm text-zinc-500">
            {results?.total ?? 0} resultado(s) para “{q}”
          </p>
        )}
      </div>

      {!q && <p className="text-zinc-500">Escribí algo en el buscador para encontrar productos.</p>}

      {results && results.items.length === 0 && (
        <p className="text-zinc-500">No encontramos productos para “{q}”.</p>
      )}

      {results && results.items.length > 0 && (
        <>
          <div className="grid grid-cols-2 gap-4 sm:grid-cols-3 lg:grid-cols-4">
            {results.items.map((p) => (
              <ProductCard key={p.id} product={p} />
            ))}
          </div>
          <Pager
            page={results.page}
            pageSize={results.pageSize}
            total={results.total}
            makeHref={(p) => `/search?q=${encodeURIComponent(q)}&page=${p}`}
          />
        </>
      )}
    </div>
  );
}
