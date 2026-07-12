# Design

UML, domain model, order state machine, ERD, and ADRs for this project.

Keep all artifacts text-based (Mermaid/PlantUML/Markdown) so they can be diffed and edited — no binary diagram files or image-only UML.

## Contents

- [`domain-model.md`](domain-model.md) — entities + ER diagram.
- [`order-state-machine.md`](order-state-machine.md) — order states, transitions, stock & pricing invariants.
- [`adr/`](adr/) — architecture decision records (Postgres, Next.js storefront, deferred invoicing, promotion targeting).

## Viewing the diagrams

The diagrams are **Mermaid** fenced code blocks (```` ```mermaid ````). They render
as pictures automatically when the `.md` is viewed in a Mermaid-aware renderer:

- **GitHub / GitLab** — render Mermaid natively. Just open the file in the web UI;
  the code block shows as a diagram (no plugin needed). Easiest way.
- **VS Code** — the built-in Markdown preview (`Ctrl+Shift+V`) does **not** render
  Mermaid on its own; install an extension like *Markdown Preview Mermaid Support*
  (or *Markdown Preview Enhanced*), then the preview shows the diagrams.
- **Ad hoc** — paste a block into <https://mermaid.live> to see/tweak it.

In a plain text editor the block stays as text until one of the above renders it.
