# ADR 0002: Next.js for the public storefront

## Status
Accepted (documented alternative recorded below, not active)

## Context
Most storefront traffic is expected to be organic search
(e.g. "pintura impermeabilizante Montevideo"). Product and category pages
must be crawlable by search engines. A pure client-rendered SPA would hurt
SEO significantly (a hard requirement for this project). The admin panel has no
such requirement, since it's internal-only.

## Decision
Use **Next.js** (React) for the public storefront, server-rendering product
and category pages. The admin panel remains a separate Angular 19 SPA with
no SEO requirement.

## Alternative considered (not active)
If delivery speed is prioritized over storefront ecosystem depth, the
storefront may be swapped to **Angular 19 + SSR** (`@angular/ssr`) instead,
keeping the rest of the stack unchanged. This would let the team share one
frontend framework across storefront and admin. Not chosen initially because
Next.js has a more mature e-commerce/SEO ecosystem (image optimization,
metadata API, ISR for catalog pages). If this switch is made later, update
this ADR's status rather than writing a new one.

## Consequences
- Storefront and admin are two different frontend frameworks/toolchains
  (Next.js vs Angular), each with its own CI workflow and deploy target.
- Storefront talks to the .NET API over HTTP; product images are served
  from object storage (Cloudflare R2 / S3-compatible), never the app server.
