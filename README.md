# Database Script Manager (DbScriptManager)

A modern, responsive, client-side web application built with **HTML5, CSS3, and JavaScript** to organize, manage, reorder, preview, and export database migration and schema scripts.

---

## 🌟 Key Features

1. **4-Tier Organization**:
   - **Projects**: Top-level containers (e.g. `E-Commerce Platform`, `Core Services`).
   - **Releases**: Sprints or versions within a project (e.g. `Release 2.4.0`, `Sprint 42`).
   - **Databases**: Databases within a release (e.g. `AuthDB`, `BillingDB`, `MySQL_Main`).
   - **Scripts**: Individual SQL scripts belonging to that database.

2. **Intuitive Navigation**:
   - Clickable breadcrumb trail (`Projects / Project / Release / Database`) for fast switching between levels.
   - Dedicated "Back" buttons and home shortcut.

3. **Interactive Script List**:
   - **Always-Visible Description**: Script descriptions are displayed directly under the script name for immediate clarity.
   - **Drag-and-Drop Reordering**: Grab the drag handle (`⠿`) to reorder scripts in the execution sequence on the fly.
   - **Click to View**: Clicking anywhere on a script row opens a large, clean SQL viewer modal with line counts and character statistics.

4. **Script Actions & Modals**:
   - **Add Script**: Modal prompt for Script Name (required), SQL Content (required), and Description (optional) with real-time line count.
   - **Script Viewer Modal**:
     - `Copy to Clipboard`: Quickly copy single script.
     - `Edit`: Update name, description, or SQL text.
     - `Delete`: Safe deletion with confirmation prompt.
   - **Copy All to Clipboard**: Concatenates all scripts in order into standard delimiter format and copies immediately to clipboard with toast notification.
   - **Download Script File**:
     - Modal prompt asking for Environment name (optional, e.g. `DEV`, `QA`, `PROD`) and File Name.
     - Default naming pattern: `<project-name> <release-name> <db-name> <env>.sql`.
     - Automatically updates suggested file name as you type the environment name.

5. **Standard Concatenation Format**:
   ```sql
   ------------------------
   1. <name> - Start
   ------------------------

   script....

   ------------------------
   <name> - End
   ------------------------
   ```

6. **Persistence & Portability**:
   - Built on **IndexedDB** so you never hit `localStorage` 5MB storage limits when working with large SQL scripts.
   - **Backup & Restore**: Export all data into a `.json` backup file anytime and restore it across browsers or machines.

7. **Themes**:
   - Toggle between sleek **Dark Theme** (default) and **Light Theme** with instant preference persistence.

---

## 🚀 How to Run

No build step, node modules, or server required!

Simply open `index.html` in your web browser:
- Double click `index.html` in File Explorer, or
- Right click `index.html` and select **Open with > Chrome / Edge / Firefox / Safari**, or
- Serve using any static server (e.g., Live Server in VS Code, `npx serve .`, or `python -m http.server`).

---

## 📁 Project Structure

```text
DbScriptManager/
├── index.html           # Main application HTML markup, breadcrumbs, modals, and templates
├── README.md            # Documentation and feature guide
├── css/
│   └── style.css        # Modern responsive dark/light styling, animations, and hover transitions
└── js/
    ├── storage.js       # IndexedDB engine with cascading deletes and JSON backup/restore
    ├── exporter.js      # Delimiter script formatter, clipboard copy, and file download
    ├── ui.js            # DOM renderer, drag & drop, modal controller, toast alerts, theme manager
    └── app.js           # Application state, view routing, and event orchestration
```
