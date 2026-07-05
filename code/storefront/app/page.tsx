import Link from 'next/link';
import { getSections, getProducts } from './lib/api';
import { ProductCard } from './components/ProductCard';

export default async function Home() {
  const sections = await getSections();
  // A few recent products across the whole catalog for the landing grid.
  const featured = await getProducts({ pageSize: 8 });

  return (
    <div className="flex flex-col gap-12">
      <section className="rounded-2xl bg-gradient-to-br from-blue-600 to-indigo-700 px-8 py-14 text-white">
        <h1 className="max-w-2xl text-3xl font-bold leading-tight sm:text-4xl">
          Pinturas para tu auto y tu hogar, en Montevideo.
        </h1>
        <p className="mt-3 max-w-xl text-blue-100">
          Esmaltes, impermeabilizantes, barnices y más. Elegí tu sección y comprá online.
        </p>
        <div className="mt-6 flex flex-wrap gap-3">
          {sections.map((s) => (
            <Link
              key={s.slug}
              href={`/${s.slug}`}
              className="rounded-lg bg-white px-5 py-2.5 font-medium text-blue-700 hover:bg-blue-50"
            >
              {s.name} →
            </Link>
          ))}
        </div>
      </section>

      <section>
        <div className="mb-4 flex items-baseline justify-between">
          <h2 className="text-xl font-semibold text-zinc-900">Destacados</h2>
        </div>
        {featured.items.length === 0 ? (
          <p className="text-zinc-500">Todavía no hay productos cargados.</p>
        ) : (
          <div className="grid grid-cols-2 gap-4 sm:grid-cols-3 lg:grid-cols-4">
            {featured.items.map((p) => (
              <ProductCard key={p.id} product={p} />
            ))}
          </div>
        )}
      </section>
    </div>
  );
}
