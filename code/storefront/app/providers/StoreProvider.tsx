'use client';

import { createContext, useCallback, useContext, useEffect, useMemo, useState } from 'react';
import type { Cart, CheckoutInfo } from '../lib/types';
import { authApi, cartApi, orderApi } from '../lib/client-api';

const CART_TOKEN_KEY = 'sf.cartToken';
const SESSION_KEY = 'sf.session';

interface SessionInfo {
  token: string;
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
    token = crypto.randomUUID();
    localStorage.setItem(CART_TOKEN_KEY, token);
  }
  return token;
}

export function StoreProvider({ children }: { children: React.ReactNode }) {
  const [ready, setReady] = useState(false);
  const [cart, setCart] = useState<Cart | null>(null);
  const [user, setUser] = useState<SessionInfo | null>(null);

  const session = user?.token ?? null;

  const loadCart = useCallback(async (sessionToken: string | null) => {
    const token = ensureCartToken();
    const c = await cartApi.get(sessionToken, token);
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
        await loadCart(restored?.token ?? null);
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

  const refresh = useCallback(() => loadCart(session), [loadCart, session]);

  const addToCart = useCallback(
    async (variantId: string, quantity: number) => {
      const c = await cartApi.addItem(session, ensureCartToken(), variantId, quantity);
      setCart(c);
    },
    [session],
  );

  const updateItem = useCallback(
    async (itemId: string, quantity: number) => {
      const c = await cartApi.updateItem(session, ensureCartToken(), itemId, quantity);
      setCart(c);
    },
    [session],
  );

  const removeItem = useCallback(
    async (itemId: string) => {
      const c = await cartApi.removeItem(session, ensureCartToken(), itemId);
      setCart(c);
    },
    [session],
  );

  const finishLogin = useCallback(async (info: SessionInfo) => {
    localStorage.setItem(SESSION_KEY, JSON.stringify(info));
    setUser(info);
    // Merge the anonymous cart into the customer cart, then reload.
    const merged = await cartApi.adopt(info.token, ensureCartToken());
    setCart(merged);
  }, []);

  const login = useCallback(
    async (email: string, password: string) => {
      const res = await authApi.login(email, password);
      await finishLogin({ token: res.sessionToken, email: res.email, fullName: res.fullName });
    },
    [finishLogin],
  );

  const register = useCallback(
    async (email: string, password: string, fullName: string) => {
      const res = await authApi.register(email, password, fullName);
      await finishLogin({ token: res.sessionToken, email: res.email, fullName: res.fullName });
    },
    [finishLogin],
  );

  const logout = useCallback(() => {
    // Best-effort server-side revocation so the token stops working immediately.
    if (user) {
      authApi.logout(user.token).catch(() => {});
    }
    localStorage.removeItem(SESSION_KEY);
    setUser(null);
    loadCart(null).catch(() => setCart(null));
  }, [user, loadCart]);

  const checkout = useCallback(
    async (info: CheckoutInfo) => {
      if (!user || !cart) {
        throw new Error('Tenés que iniciar sesión para finalizar la compra.');
      }
      const order = await orderApi.checkout(user.token, cart.id, info);
      await loadCart(user.token); // cart is now emptied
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
