# ADR 0001: PostgreSQL instead of SQL Server

## Status
Accepted

## Context
Prior work (DarkKitchen) used SQL Server + EF Core. This project targets
Render as the hosting platform, where managed SQL Server is not offered
(or is significantly more expensive than managed Postgres), and the team
has no licensing requirement tying it to SQL Server.

## Decision
Use **PostgreSQL** via `Npgsql.EntityFrameworkCore.PostgreSQL`, hosted as a
Render managed Postgres instance with automated backups.

## Consequences
- Swap `Microsoft.EntityFrameworkCore.SqlServer` → `Npgsql.EntityFrameworkCore.PostgreSQL`;
  `UseSqlServer(...)` → `UseNpgsql(...)`.
- Migrations must be generated fresh against Postgres
  (`dotnet ef migrations add InitialCreate`) — SQL Server migrations from
  prior work cannot be ported directly.
- Watch for dialect-specific raw SQL (`FromSqlRaw`), string case sensitivity,
  and any manually-specified SQL Server column types.
- Postgres `uuid` is used natively for the GUID token auth pattern carried
  over from prior work.
