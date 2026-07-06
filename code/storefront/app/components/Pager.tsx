import Link from 'next/link';

// Server-renderable pager: plain links, no client JS needed.
export function Pager({
  page,
  pageSize,
  total,
  makeHref,
}: {
  page: number;
  pageSize: number;
  total: number;
  makeHref: (page: number) => string;
}) {
  const totalPages = Math.max(1, Math.ceil(total / pageSize));
  if (totalPages <= 1) {
    return null;
  }

  return (
    <nav className="flex items-center justify-center gap-3 text-sm">
      {page > 1 ? (
        <Link href={makeHref(page - 1)} className="rounded-md border border-zinc-300 bg-white px-3 py-1.5 hover:bg-zinc-50">
          ← Anterior
        </Link>
      ) : (
        <span className="rounded-md border border-zinc-200 px-3 py-1.5 text-zinc-300">← Anterior</span>
      )}

      <span className="text-zinc-500">
        Página {page} de {totalPages}
      </span>

      {page < totalPages ? (
        <Link href={makeHref(page + 1)} className="rounded-md border border-zinc-300 bg-white px-3 py-1.5 hover:bg-zinc-50">
          Siguiente →
        </Link>
      ) : (
        <span className="rounded-md border border-zinc-200 px-3 py-1.5 text-zinc-300">Siguiente →</span>
      )}
    </nav>
  );
}
