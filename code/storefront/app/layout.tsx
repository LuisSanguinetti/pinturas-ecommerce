import type { Metadata } from "next";
import Link from "next/link";
import { Geist, Geist_Mono } from "next/font/google";
import "./globals.css";
import { StoreProvider } from "./providers/StoreProvider";
import { Header } from "./components/Header";
import { getSections } from "./lib/api";

const geistSans = Geist({
  variable: "--font-geist-sans",
  subsets: ["latin"],
});

const geistMono = Geist_Mono({
  variable: "--font-geist-mono",
  subsets: ["latin"],
});

export const metadata: Metadata = {
  title: {
    default: "PinturasUY — Pinturas para auto y hogar en Montevideo",
    template: "%s · PinturasUY",
  },
  description:
    "Tienda de pinturas en Montevideo, Uruguay. Sección automotriz y hogar: esmaltes, impermeabilizantes, barnices y más.",
};

// The catalog is backed by a live API, so render at request time (SSR) rather than
// statically at build — the API isn't available during `next build`.
export const dynamic = "force-dynamic";

export default async function RootLayout({
  children,
}: Readonly<{
  children: React.ReactNode;
}>) {
  // Sections drive the top navigation; fetched on the server so nav is present in SSR HTML.
  const sections = await getSections();

  return (
    <html
      lang="es-UY"
      className={`${geistSans.variable} ${geistMono.variable} h-full antialiased`}
    >
      <body className="flex min-h-full flex-col">
        <StoreProvider>
          <Header sections={sections.map((s) => ({ name: s.name, slug: s.slug }))} />
          <main className="mx-auto w-full max-w-6xl flex-1 px-4 py-8">{children}</main>
          <footer className="border-t border-zinc-200 bg-white">
            <div className="mx-auto flex max-w-6xl flex-wrap items-center gap-x-6 gap-y-2 px-4 py-6 text-sm text-zinc-500">
              <span>© {new Date().getFullYear()} PinturasUY · Montevideo, Uruguay</span>
              <Link href="/legal/privacidad" className="hover:text-zinc-700">Privacidad</Link>
              <Link href="/legal/terminos" className="hover:text-zinc-700">Términos</Link>
              <Link href="/legal/devoluciones" className="hover:text-zinc-700">Devoluciones</Link>
            </div>
          </footer>
        </StoreProvider>
      </body>
    </html>
  );
}
