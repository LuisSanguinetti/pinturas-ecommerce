import { notFound } from 'next/navigation';
import type { Metadata } from 'next';

// Placeholder legal pages — the real text must come from the client (privacy is
// required by Ley 18.331 once customer data is stored). Structure/routes are
// final so only the content needs replacing.
const PAGES: Record<string, { title: string; body: string }> = {
  privacidad: {
    title: 'Política de privacidad',
    body:
      'Guardamos únicamente los datos necesarios para procesar tu compra (nombre, ' +
      'email, teléfono y dirección de entrega). No compartimos tus datos con ' +
      'terceros salvo lo necesario para el pago y la facturación electrónica. ' +
      '[CONTENIDO PENDIENTE — texto legal definitivo a definir con la empresa, ' +
      'conforme a la Ley N.º 18.331 de Protección de Datos Personales.]',
  },
  terminos: {
    title: 'Términos y condiciones',
    body:
      'Condiciones de uso de la tienda online, precios, stock y proceso de compra. ' +
      '[CONTENIDO PENDIENTE — texto definitivo a definir con la empresa.]',
  },
  devoluciones: {
    title: 'Cambios y devoluciones',
    body:
      'Política de cambios y devoluciones de productos. ' +
      '[CONTENIDO PENDIENTE — texto definitivo a definir con la empresa.]',
  },
};

type Params = { page: string };

export async function generateMetadata({ params }: { params: Promise<Params> }): Promise<Metadata> {
  const { page } = await params;
  return { title: PAGES[page]?.title ?? 'Legal' };
}

export default async function LegalPage({ params }: { params: Promise<Params> }) {
  const { page } = await params;
  const content = PAGES[page];
  if (!content) {
    notFound();
  }

  return (
    <article className="mx-auto max-w-2xl">
      <h1 className="mb-4 text-2xl font-bold text-zinc-900">{content.title}</h1>
      <p className="leading-relaxed text-zinc-600">{content.body}</p>
    </article>
  );
}
