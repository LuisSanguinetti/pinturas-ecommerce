'use client';

import { useEffect, useState } from 'react';
import Link from 'next/link';
import { useStore } from '../../providers/StoreProvider';
import { orderApi } from '../../lib/client-api';
import { formatPrice } from '../../lib/format';
import { ORDER_STATUS_LABELS, type Order } from '../../lib/types';

export default function MyOrdersPage() {
  const { ready, user } = useStore();
  const [orders, setOrders] = useState<Order[] | null>(null);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (!ready || !user) return;
    orderApi
      .mine(user.token)
      .then(setOrders)
      .catch(() => setError('No se pudieron cargar tus pedidos.'));
  }, [ready, user]);

  if (!ready) {
    return <p className="text-zinc-500">Cargando…</p>;
  }

  if (!user) {
    return (
      <div className="flex flex-col items-start gap-3">
        <h1 className="text-2xl font-bold text-zinc-900">Mis pedidos</h1>
        <p className="text-zinc-500">Iniciá sesión para ver tus pedidos.</p>
        <Link href="/account/login?returnTo=/account/orders" className="font-medium text-blue-600 hover:text-blue-700">
          Iniciar sesión →
        </Link>
      </div>
    );
  }

  return (
    <div className="flex flex-col gap-5">
      <h1 className="text-2xl font-bold text-zinc-900">Mis pedidos</h1>

      {error && <p className="text-sm text-red-600">{error}</p>}
      {orders === null && !error && <p className="text-zinc-500">Cargando pedidos…</p>}

      {orders?.length === 0 && (
        <p className="text-zinc-500">
          Todavía no hiciste ningún pedido.{' '}
          <Link href="/" className="font-medium text-blue-600">
            Ir a la tienda
          </Link>
        </p>
      )}

      {orders && orders.length > 0 && (
        <div className="overflow-x-auto rounded-xl border border-zinc-200 bg-white">
          <table className="w-full text-sm">
            <thead>
              <tr className="border-b border-zinc-200 text-left text-zinc-500">
                <th className="px-4 py-3 font-medium">Fecha</th>
                <th className="px-4 py-3 font-medium">Pedido</th>
                <th className="px-4 py-3 font-medium">Estado</th>
                <th className="px-4 py-3 text-right font-medium">Total</th>
              </tr>
            </thead>
            <tbody>
              {[...orders]
                .sort((a, b) => b.placedAt.localeCompare(a.placedAt))
                .map((o) => (
                  <tr key={o.id} className="border-b border-zinc-100 last:border-0">
                    <td className="px-4 py-3 text-zinc-600">
                      {new Date(o.placedAt).toLocaleDateString('es-UY')}
                    </td>
                    <td className="px-4 py-3 font-mono text-xs text-zinc-500">{o.id.slice(0, 8)}…</td>
                    <td className="px-4 py-3">
                      <span className="rounded-full bg-zinc-100 px-2.5 py-0.5 text-xs font-medium text-zinc-700">
                        {ORDER_STATUS_LABELS[o.status] ?? o.status}
                      </span>
                    </td>
                    <td className="px-4 py-3 text-right font-semibold">{formatPrice(o.total)}</td>
                  </tr>
                ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
}
