# Features

Route-specific components/pages, one subfolder per feature area (e.g.
`products/`, `orders/`, `inventory/`, `promotions/`). Each feature composes
Shared components and injects Core services; features should not depend on
each other directly.
