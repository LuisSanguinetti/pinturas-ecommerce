import Link from 'next/link';
import { notFound } from 'next/navigation';
import type { Metadata } from 'next';
import { getSectionBySlug, getCategories, getProducts } from '../lib/api';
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

export default async function SectionPage({
  params,
  searchParams,
}: {
  params: Promise<Params>;
  searchParams: Promise<Search>;
}) {
  const { section: slug } = await params;
  const { category, page: pageParam } = await searchParams;
  const categoryId = typeof category === 'string' ? category : undefined;
  const page = Number(typeof pageParam === 'string' ? pageParam : '1') || 1;

  const section = await getSectionBySlug(slug);
  if (!section) {
    notFound();
  }

  const [categories, products] = await Promise.all([
    getCategories(section.id),
    getProducts({ sectionId: section.id, categoryId, page, pageSize: 24 }),
  ]);

  const pageHref = (p: number) =>
    `/${slug}?${new URLSearchParams({ ...(categoryId ? { category: categoryId } : {}), page: String(p) })}`;

  return (
    <div className="flex flex-col gap-6">
      <div>
        <h1 className="text-2xl font-bold text-zinc-900">{section.name}</h1>
        <p className="text-sm text-zinc-500">{products.total} producto(s)</p>
      </div>

      {categories.length > 0 && (
        <nav className="flex flex-wrap gap-2">
          <Link
            href={`/${slug}`}
            className={`rounded-full border px-3 py-1 text-sm ${
              !categoryId ? 'border-blue-600 bg-blue-600 text-white' : 'border-zinc-300 bg-white text-zinc-700'
            }`}
          >
            Todas
          </Link>
          {categories.map((c) => (
            <Link
              key={c.id}
              href={`/${slug}?category=${c.id}`}
              className={`rounded-full border px-3 py-1 text-sm ${
                categoryId === c.id ? 'border-blue-600 bg-blue-600 text-white' : 'border-zinc-300 bg-white text-zinc-700'
              }`}
            >
              {c.name}
            </Link>
          ))}
        </nav>
      )}

      {products.items.length === 0 ? (
        <p className="text-zinc-500">No hay productos en esta sección todavía.</p>
      ) : (
        <>
          <div className="grid grid-cols-2 gap-4 sm:grid-cols-3 lg:grid-cols-4">
            {products.items.map((p) => (
              <ProductCard key={p.id} product={p} />
            ))}
          </div>
          <Pager page={products.page} pageSize={products.pageSize} total={products.total} makeHref={pageHref} />
        </>
      )}
    </div>
  );
}
