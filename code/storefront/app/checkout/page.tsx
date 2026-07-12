'use client';

import { useState } from 'react';
import Link from 'next/link';
import { useStore } from '../providers/StoreProvider';
import { AuthForm } from '../components/AuthForm';
import { formatPrice } from '../lib/format';
import { DeliveryMethod } from '../lib/types';

export default function CheckoutPage() {
  const { ready, user, cart, checkout } = useStore();
  const [placing, setPlacing] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [orderId, setOrderId] = useState<string | null>(null);

  const [deliveryMethod, setDeliveryMethod] = useState<DeliveryMethod>(DeliveryMethod.Pickup);
  const [contactPhone, setContactPhone] = useState('');
  const [shippingAddress, setShippingAddress] = useState('');
  const [shippingCity, setShippingCity] = useState('Montevideo');
  const [notes, setNotes] = useState('');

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
        <div className="flex gap-4">
          <Link href="/account/orders" className="font-medium text-blue-600 hover:text-blue-700">
            Ver mis pedidos
          </Link>
          <Link href="/" className="font-medium text-blue-600 hover:text-blue-700">
            ← Volver a la tienda
          </Link>
        </div>
      </div>
    );
  }

  const items = cart?.items ?? [];
  const subtotal = items.reduce((sum, i) => sum + i.unitPrice * i.quantity, 0);
  const discountTotal = items.reduce((sum, i) => sum + (i.lineDiscount ?? 0), 0);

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

  async function placeOrder(e: React.FormEvent) {
    e.preventDefault();
    setPlacing(true);
    setError(null);
    try {
      const result = await checkout({
        deliveryMethod,
        contactPhone,
        shippingAddress: deliveryMethod === DeliveryMethod.Delivery ? shippingAddress : null,
        shippingCity: deliveryMethod === DeliveryMethod.Delivery ? shippingCity : null,
        notes: notes || null,
      });
      if (result.paymentUrl) {
        // Real provider configured: hand the shopper to the hosted checkout.
        window.location.href = result.paymentUrl;
        return;
      }
      setOrderId(result.orderId);
    } catch (e) {
      setError(e instanceof Error ? e.message : 'No se pudo completar el pedido.');
      setPlacing(false);
    }
  }

  return (
    <form onSubmit={placeOrder} className="mx-auto flex max-w-lg flex-col gap-5">
      <h1 className="text-2xl font-bold text-zinc-900">Checkout</h1>

      <div className="rounded-xl border border-zinc-200 bg-white p-4">
        <p className="mb-3 text-sm text-zinc-500">Comprando como {user.email}</p>
        <div className="flex flex-col gap-2">
          {items.map((i) => (
            <div key={i.id} className="flex justify-between text-sm">
              <span className="text-zinc-700">
                {i.quantity} × {i.productName} <span className="text-zinc-400">({i.variantLabel})</span>
              </span>
              {i.lineDiscount > 0 ? (
                <span className="font-medium">
                  <span className="mr-2 text-zinc-400 line-through">{formatPrice(i.unitPrice * i.quantity)}</span>
                  <span className="text-red-600">{formatPrice(i.unitPrice * i.quantity - i.lineDiscount)}</span>
                </span>
              ) : (
                <span className="font-medium">{formatPrice(i.unitPrice * i.quantity)}</span>
              )}
            </div>
          ))}
        </div>
        <div className="mt-3 flex flex-col gap-1 border-t border-zinc-200 pt-3">
          <div className="flex justify-between text-sm text-zinc-500">
            <span>Subtotal (sin impuestos)</span>
            <span>{formatPrice(subtotal)}</span>
          </div>
          {discountTotal > 0 && (
            <div className="flex justify-between text-sm font-medium text-red-600">
              <span>Descuento por promociones</span>
              <span>−{formatPrice(discountTotal)}</span>
            </div>
          )}
          <div className="flex justify-between">
            <span className="text-zinc-600">Total (sin impuestos)</span>
            <span className="font-bold">{formatPrice(subtotal - discountTotal)}</span>
          </div>
        </div>
      </div>

      <div className="flex flex-col gap-4 rounded-xl border border-zinc-200 bg-white p-4">
        <h2 className="font-semibold text-zinc-900">Entrega</h2>

        <div className="flex gap-4 text-sm">
          <label className="flex items-center gap-2">
            <input
              type="radio"
              name="delivery"
              checked={deliveryMethod === DeliveryMethod.Pickup}
              onChange={() => setDeliveryMethod(DeliveryMethod.Pickup)}
            />
            Retiro en el local
          </label>
          <label className="flex items-center gap-2">
            <input
              type="radio"
              name="delivery"
              checked={deliveryMethod === DeliveryMethod.Delivery}
              onChange={() => setDeliveryMethod(DeliveryMethod.Delivery)}
            />
            Envío a domicilio
          </label>
        </div>

        <label className="flex flex-col gap-1 text-sm">
          <span className="font-medium text-zinc-600">Teléfono de contacto *</span>
          <input
            type="tel"
            required
            value={contactPhone}
            onChange={(e) => setContactPhone(e.target.value)}
            placeholder="099 123 456"
            className="rounded-md border border-zinc-300 px-3 py-2"
          />
        </label>

        {deliveryMethod === DeliveryMethod.Delivery && (
          <>
            <label className="flex flex-col gap-1 text-sm">
              <span className="font-medium text-zinc-600">Dirección *</span>
              <input
                required
                value={shippingAddress}
                onChange={(e) => setShippingAddress(e.target.value)}
                placeholder="Av. Italia 1234, apto 101"
                className="rounded-md border border-zinc-300 px-3 py-2"
              />
            </label>
            <label className="flex flex-col gap-1 text-sm">
              <span className="font-medium text-zinc-600">Ciudad</span>
              <input
                value={shippingCity}
                onChange={(e) => setShippingCity(e.target.value)}
                className="rounded-md border border-zinc-300 px-3 py-2"
              />
            </label>
          </>
        )}

        <label className="flex flex-col gap-1 text-sm">
          <span className="font-medium text-zinc-600">Notas (opcional)</span>
          <textarea
            value={notes}
            onChange={(e) => setNotes(e.target.value)}
            rows={2}
            placeholder="Instrucciones para la entrega…"
            className="rounded-md border border-zinc-300 px-3 py-2"
          />
        </label>
      </div>

      {error && <p className="text-sm text-red-600">{error}</p>}

      <button
        type="submit"
        disabled={placing}
        className="rounded-md bg-blue-600 px-6 py-3 font-medium text-white hover:bg-blue-700 disabled:opacity-50"
      >
        {placing ? 'Procesando…' : 'Confirmar pedido'}
      </button>
      <p className="text-xs text-zinc-400">
        Los impuestos (IVA/IMESI) y descuentos se calculan al confirmar el pedido.
      </p>
    </form>
  );
}
