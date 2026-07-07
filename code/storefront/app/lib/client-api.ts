'use client';

import { API_BASE_URL } from './api';
import type { AuthResponse, Cart, CheckoutInfo, Order } from './types';

async function call<T>(path: string, init: RequestInit & { headers?: Record<string, string> } = {}): Promise<T> {
  const res = await fetch(`${API_BASE_URL}${path}`, {
    ...init,
    headers: { 'Content-Type': 'application/json', Accept: 'application/json', ...(init.headers ?? {}) },
  });
  if (!res.ok) {
    let detail = `Request failed (${res.status})`;
    try {
      const body = await res.json();
      detail = body?.detail ?? detail;
    } catch {
      /* non-JSON error */
    }
    throw new Error(detail);
  }
  if (res.status === 204) {
    return undefined as T;
  }
  return (await res.json()) as T;
}

// Headers for the current identity: session token if logged in, else the cart token.
function identityHeaders(sessionToken: string | null, cartToken: string): Record<string, string> {
  return sessionToken ? { 'X-Session-Token': sessionToken } : { 'X-Cart-Token': cartToken };
}

export const cartApi = {
  get: (session: string | null, cartToken: string) =>
    call<Cart>('/cart', { headers: identityHeaders(session, cartToken) }),

  addItem: (session: string | null, cartToken: string, variantId: string, quantity: number) =>
    call<Cart>('/cart/items', {
      method: 'POST',
      headers: identityHeaders(session, cartToken),
      body: JSON.stringify({ variantId, quantity }),
    }),

  updateItem: (session: string | null, cartToken: string, itemId: string, quantity: number) =>
    call<Cart>(`/cart/items/${itemId}`, {
      method: 'PUT',
      headers: identityHeaders(session, cartToken),
      body: JSON.stringify({ quantity }),
    }),

  removeItem: (session: string | null, cartToken: string, itemId: string) =>
    call<Cart>(`/cart/items/${itemId}`, { method: 'DELETE', headers: identityHeaders(session, cartToken) }),

  adopt: (session: string, cartToken: string) =>
    call<Cart>('/cart/adopt', { method: 'POST', headers: { 'X-Session-Token': session, 'X-Cart-Token': cartToken } }),
};

export const authApi = {
  login: (email: string, password: string) =>
    call<AuthResponse>('/auth/login', { method: 'POST', body: JSON.stringify({ email, password }) }),

  register: (email: string, password: string, fullName: string) =>
    call<AuthResponse>('/auth/register', { method: 'POST', body: JSON.stringify({ email, password, fullName }) }),

  // Revokes the session server-side so the token stops working immediately.
  logout: (session: string) =>
    call<void>('/auth/logout', { method: 'POST', headers: { 'X-Session-Token': session } }),
};

export const orderApi = {
  checkout: (session: string, cartId: string, info: CheckoutInfo) =>
    call<Order>('/orders/checkout', {
      method: 'POST',
      headers: { 'X-Session-Token': session },
      body: JSON.stringify({ cartId, ...info }),
    }),

  mine: (session: string) =>
    call<Order[]>('/orders/mine', { headers: { 'X-Session-Token': session } }),
};
