# CLAUDE.md

Shopping-list application, one repository:

- `backend/`: ASP.NET Core 10 API (EF Core 9, see DOCUMENTATION.md) (MariaDB, Identity, JWT). It also serves the Angular build from `backend/wwwroot` (generated, not versioned).
- `frontend/`: Angular 21 app. Details in `frontend/CLAUDE.md`; run npm commands from that folder.
- `deploy/`: database migration and deployment scripts (see `deploy/README.md`); credentials come from environment variables.

`build.ps1` builds both into `publish/` (generated, not versioned). `deploy/update-db.ps1` migrates the production database. Architecture and Linux deployment: `DOCUMENTATION.md`.

Claude Code setup: `.claude/` hooks block edits to migrations, `.env*` and lock files, format `.cs` and type-check frontend `.ts` after edits. `.mcp.json` provides `context7` and `playwright`.
