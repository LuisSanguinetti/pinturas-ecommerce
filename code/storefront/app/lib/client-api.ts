'use client';

import { API_BASE_URL } from './api';
import type { AuthResponse, Cart, CheckoutInfo, Order } from './types';

async function call<T>(path: string, init: RequestInit & { headers?: Record<string, string> } = {}): Promise<T> {
  const res = await fetch(`${API_BASE_URL}${path}`, {
    ...init,
    credentials: 'include',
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

// Always send the cart token. If the session cookie is valid the backend uses the
// customer cart and ignores the token; if the cookie is missing/expired/revoked it
// falls back to THIS token cart instead of creating a brand-new cart on every request
// (which is what made previously-added items disappear when `sf.session` and the
// cookie went out of sync). `loggedIn` is kept for call-site clarity.
function identityHeaders(_loggedIn: boolean, cartToken: string): Record<string, string> {
  return { 'X-Cart-Token': cartToken };
}

export const cartApi = {
  get: (loggedIn: boolean, cartToken: string) =>
    call<Cart>('/cart', { headers: identityHeaders(loggedIn, cartToken) }),

  addItem: (loggedIn: boolean, cartToken: string, variantId: string, quantity: number) =>
    call<Cart>('/cart/items', {
      method: 'POST',
      headers: identityHeaders(loggedIn, cartToken),
      body: JSON.stringify({ variantId, quantity }),
    }),

  updateItem: (loggedIn: boolean, cartToken: string, itemId: string, quantity: number) =>
    call<Cart>(`/cart/items/${itemId}`, {
      method: 'PUT',
      headers: identityHeaders(loggedIn, cartToken),
      body: JSON.stringify({ quantity }),
    }),

  removeItem: (loggedIn: boolean, cartToken: string, itemId: string) =>
    call<Cart>(`/cart/items/${itemId}`, { method: 'DELETE', headers: identityHeaders(loggedIn, cartToken) }),

  adopt: (cartToken: string) =>
    call<Cart>('/cart/adopt', { method: 'POST', headers: { 'X-Cart-Token': cartToken } }),
};

export const authApi = {
  login: (email: string, password: string) =>
    call<AuthResponse>('/auth/login', { method: 'POST', body: JSON.stringify({ email, password }) }),

  register: (email: string, password: string, fullName: string) =>
    call<AuthResponse>('/auth/register', { method: 'POST', body: JSON.stringify({ email, password, fullName }) }),

  // Revokes the session server-side and clears the httpOnly cookie.
  logout: () => call<void>('/auth/logout', { method: 'POST' }),
};

export const orderApi = {
  checkout: (cartId: string, info: CheckoutInfo) =>
    call<Order>('/orders/checkout', {
      method: 'POST',
      body: JSON.stringify({ cartId, ...info }),
    }),

  mine: () => call<Order[]>('/orders/mine'),
};
