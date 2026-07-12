'use client';

import { createContext, useCallback, useContext, useEffect, useMemo, useState } from 'react';
import type { Cart, CheckoutInfo } from '../lib/types';
import { authApi, cartApi, orderApi } from '../lib/client-api';

const CART_TOKEN_KEY = 'sf.cartToken';
const SESSION_KEY = 'sf.session';

interface SessionInfo {
  email: string;
  fullName: string;
}

interface StoreState {
  ready: boolean;
  cart: Cart | null;
  cartCount: number;
  user: SessionInfo | null;
  addToCart: (variantId: string, quantity: number) => Promise<void>;
  updateItem: (itemId: string, quantity: number) => Promise<void>;
  removeItem: (itemId: string) => Promise<void>;
  refresh: () => Promise<void>;
  login: (email: string, password: string) => Promise<void>;
  register: (email: string, password: string, fullName: string) => Promise<void>;
  logout: () => void;
  checkout: (info: CheckoutInfo) => Promise<{ orderId: string; paymentUrl: string | null }>;
}

const StoreContext = createContext<StoreState | null>(null);

function ensureCartToken(): string {
  let token = localStorage.getItem(CART_TOKEN_KEY);
  if (!token) {
    token = randomGuid();
    localStorage.setItem(CART_TOKEN_KEY, token);
  }
  return token;
}

function randomGuid(): string {
  if (crypto.randomUUID) {
    return crypto.randomUUID();
  }

  return '10000000-1000-4000-8000-100000000000'.replace(/[018]/g, (c) =>
    (Number(c) ^ (crypto.getRandomValues(new Uint8Array(1))[0] & (15 >> (Number(c) / 4)))).toString(16),
  );
}

export function StoreProvider({ children }: { children: React.ReactNode }) {
  const [ready, setReady] = useState(false);
  const [cart, setCart] = useState<Cart | null>(null);
  const [user, setUser] = useState<SessionInfo | null>(null);

  const loggedIn = user !== null;

  const loadCart = useCallback(async (isLoggedIn: boolean) => {
    const token = ensureCartToken();
    const c = await cartApi.get(isLoggedIn, token);
    setCart(c);
  }, []);

  useEffect(() => {
    let cancelled = false;

    async function init() {
      ensureCartToken();
      const raw = localStorage.getItem(SESSION_KEY);
      const restored = raw ? (JSON.parse(raw) as SessionInfo) : null;
      if (cancelled) return;
      setUser(restored);
      try {
        await loadCart(restored !== null);
      } catch {
        if (!cancelled) setCart(null);
      } finally {
        if (!cancelled) setReady(true);
      }
    }

    init();
    return () => {
      cancelled = true;
    };
  }, [loadCart]);

  const refresh = useCallback(() => loadCart(loggedIn), [loadCart, loggedIn]);

  const addToCart = useCallback(
    async (variantId: string, quantity: number) => {
      const c = await cartApi.addItem(loggedIn, ensureCartToken(), variantId, quantity);
      setCart(c);
    },
    [loggedIn],
  );

  const updateItem = useCallback(
    async (itemId: string, quantity: number) => {
      const c = await cartApi.updateItem(loggedIn, ensureCartToken(), itemId, quantity);
      setCart(c);
    },
    [loggedIn],
  );

  const removeItem = useCallback(
    async (itemId: string) => {
      const c = await cartApi.removeItem(loggedIn, ensureCartToken(), itemId);
      setCart(c);
    },
    [loggedIn],
  );

  const finishLogin = useCallback(async (info: SessionInfo) => {
    localStorage.setItem(SESSION_KEY, JSON.stringify(info));
    setUser(info);
    // Merge the anonymous cart into the customer cart, then reload.
    const merged = await cartApi.adopt(ensureCartToken());
    setCart(merged);
  }, []);

  const login = useCallback(
    async (email: string, password: string) => {
      const res = await authApi.login(email, password);
      await finishLogin({ email: res.email, fullName: res.fullName });
    },
    [finishLogin],
  );

  const register = useCallback(
    async (email: string, password: string, fullName: string) => {
      const res = await authApi.register(email, password, fullName);
      await finishLogin({ email: res.email, fullName: res.fullName });
    },
    [finishLogin],
  );

  const logout = useCallback(() => {
    // Best-effort server-side revocation so the token stops working immediately.
    if (user) authApi.logout().catch(() => {});
    localStorage.removeItem(SESSION_KEY);
    setUser(null);
    loadCart(false).catch(() => setCart(null));
  }, [user, loadCart]);

  const checkout = useCallback(
    async (info: CheckoutInfo) => {
      if (!user || !cart) {
        throw new Error('Tenés que iniciar sesión para finalizar la compra.');
      }
      const order = await orderApi.checkout(cart.id, info);
      await loadCart(true); // cart is now emptied
      return { orderId: order.id, paymentUrl: order.paymentUrl ?? null };
    },
    [user, cart, loadCart],
  );

  const cartCount = useMemo(() => (cart?.items ?? []).reduce((n, i) => n + i.quantity, 0), [cart]);

  const value: StoreState = {
    ready,
    cart,
    cartCount,
    user,
    addToCart,
    updateItem,
    removeItem,
    refresh,
    login,
    register,
    logout,
    checkout,
  };

  return <StoreContext.Provider value={value}>{children}</StoreContext.Provider>;
}

export function useStore(): StoreState {
  const ctx = useContext(StoreContext);
  if (!ctx) {
    throw new Error('useStore must be used within StoreProvider');
  }
  return ctx;
}
