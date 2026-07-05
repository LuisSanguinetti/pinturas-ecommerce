'use client';

import { useState } from 'react';
import Link from 'next/link';
import { useStore } from '../providers/StoreProvider';
import { AuthForm } from '../components/AuthForm';
import { formatPrice } from '../lib/format';

export default function CheckoutPage() {
  const { ready, user, cart, checkout } = useStore();
  const [placing, setPlacing] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [orderId, setOrderId] = useState<string | null>(null);

  if (!ready) {
    return <p className="text-zinc-500">Cargando…</p>;
  }

  if (orderId) {
    return (
      <div className="mx-auto flex max-w-lg flex-col items-start gap-4 rounded-xl border border-green-200 bg-green-50 p-6">
        <h1 className="text-2xl font-bold text-green-800">¡Pedido registrado!</h1>
        <p className="text-zinc-700">
          Tu pedido <span className="font-mono text-sm">{orderId}</span> quedó en estado{' '}
          <strong>pago pendiente</strong>.
        </p>
        <p className="text-sm text-zinc-500">
          Nota: la pasarela de pago (Mercado Pago / dLocal) todavía no está conectada, así que el
          pago se confirma manualmente por ahora.
        </p>
        <Link href="/" className="font-medium text-blue-600 hover:text-blue-700">
          ← Volver a la tienda
        </Link>
      </div>
    );
  }

  const items = cart?.items ?? [];
  const subtotal = items.reduce((sum, i) => sum + i.unitPrice * i.quantity, 0);

  if (items.length === 0) {
    return (
      <div className="flex flex-col items-start gap-4">
        <h1 className="text-2xl font-bold text-zinc-900">Checkout</h1>
        <p className="text-zinc-500">Tu carrito está vacío.</p>
        <Link href="/" className="font-medium text-blue-600 hover:text-blue-700">
          ← Seguir comprando
        </Link>
      </div>
    );
  }

  if (!user) {
    return (
      <div className="flex flex-col items-center gap-4">
        <p className="text-zinc-600">Iniciá sesión o creá una cuenta para finalizar tu compra.</p>
        <AuthForm onDone={() => setError(null)} />
      </div>
    );
  }

  async function placeOrder() {
    setPlacing(true);
    setError(null);
    try {
      const id = await checkout();
      setOrderId(id);
    } catch (e) {
      setError(e instanceof Error ? e.message : 'No se pudo completar el pedido.');
      setPlacing(false);
    }
  }

  return (
    <div className="mx-auto flex max-w-lg flex-col gap-5">
      <h1 className="text-2xl font-bold text-zinc-900">Checkout</h1>

      <div className="rounded-xl border border-zinc-200 bg-white p-4">
        <p className="mb-3 text-sm text-zinc-500">Comprando como {user.email}</p>
        <div className="flex flex-col gap-2">
          {items.map((i) => (
            <div key={i.id} className="flex justify-between text-sm">
              <span className="text-zinc-700">
                {i.quantity} × {i.productName} <span className="text-zinc-400">({i.variantLabel})</span>
              </span>
              <span className="font-medium">{formatPrice(i.unitPrice * i.quantity)}</span>
            </div>
          ))}
        </div>
        <div className="mt-3 flex justify-between border-t border-zinc-200 pt-3">
          <span className="text-zinc-600">Subtotal (sin impuestos)</span>
          <span className="font-bold">{formatPrice(subtotal)}</span>
        </div>
      </div>

      {error && <p className="text-sm text-red-600">{error}</p>}

      <button
        onClick={placeOrder}
        disabled={placing}
        className="rounded-md bg-blue-600 px-6 py-3 font-medium text-white hover:bg-blue-700 disabled:opacity-50"
      >
        {placing ? 'Procesando…' : 'Confirmar pedido'}
      </button>
      <p className="text-xs text-zinc-400">
        Los impuestos (IVA/IMESI) y descuentos se calculan al confirmar el pedido.
      </p>
    </div>
  );
}
