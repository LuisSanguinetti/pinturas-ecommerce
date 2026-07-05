'use client';

import Link from 'next/link';
import { useStore } from '../providers/StoreProvider';

export function Header({ sections }: { sections: { name: string; slug: string }[] }) {
  const { cartCount, user, logout } = useStore();

  return (
    <header className="sticky top-0 z-20 border-b border-zinc-200 bg-white/90 backdrop-blur">
      <div className="mx-auto flex max-w-6xl items-center gap-6 px-4 py-3">
        <Link href="/" className="text-lg font-bold tracking-tight text-zinc-900">
          Pinturas<span className="text-blue-600">UY</span>
        </Link>

        <nav className="flex items-center gap-4 text-sm font-medium text-zinc-600">
          {sections.map((s) => (
            <Link key={s.slug} href={`/${s.slug}`} className="hover:text-zinc-900">
              {s.name}
            </Link>
          ))}
        </nav>

        <div className="ml-auto flex items-center gap-4 text-sm">
          {user ? (
            <>
              <span className="hidden text-zinc-500 sm:inline">Hi, {user.fullName || user.email}</span>
              <button onClick={logout} className="text-zinc-600 hover:text-zinc-900">
                Log out
              </button>
            </>
          ) : (
            <Link href="/account/login" className="text-zinc-600 hover:text-zinc-900">
              Sign in
            </Link>
          )}
          <Link
            href="/cart"
            className="relative rounded-md bg-blue-600 px-3 py-1.5 font-medium text-white hover:bg-blue-700"
          >
            Cart
            {cartCount > 0 && (
              <span className="ml-1 rounded-full bg-white px-1.5 text-xs font-semibold text-blue-700">
                {cartCount}
              </span>
            )}
          </Link>
        </div>
      </div>
    </header>
  );
}
