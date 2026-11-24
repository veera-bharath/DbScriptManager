# DbScriptManager — Project Roadmap & Task Tracker

> Enterprise Database Script & Release Management Platform  
> **Tech Stack**: ASP.NET Core Web API (.NET 10), C#, Entity Framework Core, Microsoft SQL Server (MSSQL), Angular / Modern Web UI, Spectre.Console CLI, Model Context Protocol (MCP) Server for AI.

---

## 📊 Overall Progress Summary

| Phase | Description | Status |
| :--- | :--- | :--- |
| **Phase 0** | GitHub Repository & Daily Workflow Setup | 🟢 Completed |
| **Phase 1** | Core API & Local MSSQL (C#, EF Core) | ⚪ Pending |
| **Phase 2** | Enterprise Web Dashboard (Frontend) | ⚪ Pending |
| **Phase 3** | Developer CLI (`dbm` with Spectre.Console) | ⚪ Pending |
| **Phase 4** | AI & MCP Server (Model Context Protocol) | ⚪ Pending |
| **Phase 5** | Enterprise Hardening, CI/CD & Polish | ⚪ Pending |

---

## 📋 Phase-by-Phase Checklist

### Phase 0: GitHub Repository & Daily Workflow Setup
- [x] Select repository visibility (`Public` under `veera-bharath`)
- [x] Create comprehensive `.gitignore` (.NET, Visual Studio, Angular, MSSQL, OS files)
- [x] Create local `ROADMAP.md` progress tracker
- [x] Initialize local Git repository (`git init -b main`)
- [x] Create initial commit
- [x] Create and push to public GitHub repository ([veera-bharath/DbScriptManager](https://github.com/veera-bharath/DbScriptManager))

---

### Phase 1: Core API & Local MSSQL (C#, EF Core)
- [ ] Initialize .NET 10 Solution (`DbScriptManager.sln`)
  - [ ] `DbScriptManager.Core` (Domain entities and business contracts)
  - [ ] `DbScriptManager.Infrastructure` (EF Core `AppDbContext`, MSSQL migrations)
  - [ ] `DbScriptManager.Api` (ASP.NET Core Web API controllers, Swagger, DI)
- [ ] Define C# Entity Models:
  - [ ] `Project` (Id, Name, CreatedAt, Releases)
  - [ ] `Release` (Id, ProjectId, Name, Description, CreatedAt, Databases)
  - [ ] `DatabaseTarget` (Id, ReleaseId, Name, Description, CreatedAt, Scripts)
  - [ ] `ScriptItem` (Id, DatabaseId, OrderIndex, Name, Description, Content, CreatedAt, UpdatedAt)
- [ ] Configure EF Core `AppDbContext` with cascading delete and `nvarchar(max)` script storage
- [ ] Configure connection string in `appsettings.Development.json` pointing to local `.\SQLEXPRESS`
- [ ] Create initial EF Core migration (`InitialCreate`)
- [ ] Apply migration to local `.\SQLEXPRESS` to create `DbScriptManagerDB` and tables
- [ ] Build REST API Controllers:
  - [ ] Projects Controller (CRUD)
  - [ ] Releases Controller (CRUD under project)
  - [ ] Databases Controller (CRUD under release)
  - [ ] Scripts Controller (CRUD, detail view)
  - [ ] Reorder Endpoint (`PUT /api/scripts/reorder`)
  - [ ] Export/Bundle Endpoint (`GET /api/export/bundle`) with delimiter formatting
- [ ] Test API endpoints via Swagger UI

---

### Phase 2: Enterprise Web Dashboard (Frontend)
- [ ] Set up modern web application connected to ASP.NET Core Web API
- [ ] Navigation:
  - [ ] Hierarchical breadcrumb chips: `Projects` ➔ `Releases` ➔ `Databases` ➔ `Scripts`
  - [ ] Fast search & filter across projects and scripts
- [ ] Script Management View:
  - [ ] Script list with drag-and-drop reordering
  - [ ] Always-visible descriptions under script names
  - [ ] Dedicated size badges (`X lines`)
  - [ ] Monospace code viewer modal with line numbers and copy feedback
  - [ ] Add/Edit script modal with live line counter
- [ ] Export Actions:
  - [ ] "Copy All to Clipboard" with standard start/end delimiters
  - [ ] "Download SQL File" with custom environment name prompt (`<project> <release> <db> <env>.sql`)

---

### Phase 3: Developer CLI Tool (`dbm`)
- [ ] Create `DbScriptManager.Cli` project using C# and `Spectre.Console`
- [ ] Implement Commands:
  - [ ] `dbm list`: List scripts in a release/database with interactive tables
  - [ ] `dbm add`: Add a single script file from terminal
  - [ ] `dbm import`: Bulk import a folder of `.sql` files into a release database
  - [ ] `dbm export`: Generate bundled `.sql` file for deployment pipelines
- [ ] Package as .NET Global Tool and standalone single executable binary (`.exe`)

---

### Phase 4: AI & MCP Server (Model Context Protocol)
- [ ] Create `DbScriptManager.McpServer` implementing the official Model Context Protocol
- [ ] Expose MCP Tools for LLMs (Cursor, Claude Desktop, Copilot):
  - [ ] `list_scripts`: Read scripts in a release
  - [ ] `get_script`: Read full SQL script content
  - [ ] `add_script`: AI writes and saves a new migration script directly
  - [ ] `get_bundle`: AI retrieves the full bundled script
  - [ ] `review_scripts`: AI lints pending scripts for safety, missing indexes, and performance risks

---

### Phase 5: Enterprise Hardening, CI/CD & Polish
- [ ] API Key authentication for CLI and CI/CD pipelines
- [ ] GitHub Actions / Azure DevOps sample workflow configurations
- [ ] Audit logging for script modifications (who changed what and when)
- [ ] Final testing, release documentation, and user guide
