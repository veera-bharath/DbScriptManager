/**
 * Main Application Controller for DbScriptManager
 * YouTube Styled UI Architecture
 */

(function () {
  // Application State
  const state = {
    view: 'projects', // 'projects' | 'releases' | 'databases' | 'scripts'
    currentProject: null,
    currentRelease: null,
    currentDatabase: null,
    projects: [],
    releases: [],
    databases: [],
    scripts: [],
    searchQuery: '',
    editingItemType: null, // 'project' | 'release' | 'database'
    editingItemId: null,
    editingScriptId: null
  };

  // Initialize
  async function init() {
    UI.initTheme();

    try {
      await DB.openDB();
    } catch (e) {
      console.error('Failed to initialize DB:', e);
      UI.showToast('Failed to initialize database: ' + e.message, 'error');
    }

    bindGlobalEvents();
    renderCurrentView();
  }

  // ----------------- Global Event Bindings -----------------
  function bindGlobalEvents() {
    // Theme toggle
    document.getElementById('btnThemeToggle').addEventListener('click', () => {
      UI.toggleTheme();
    });

    // Home / Brand click
    document.getElementById('brandHome').addEventListener('click', () => {
      navigateTo('projects');
    });

    // Modal close buttons
    document.querySelectorAll('[data-close-modal]').forEach((btn) => {
      btn.addEventListener('click', () => UI.closeAllModals());
    });

    // Close modal on backdrop click
    document.querySelectorAll('.modal-backdrop').forEach((backdrop) => {
      backdrop.addEventListener('click', (e) => {
        if (e.target === backdrop) UI.closeAllModals();
      });
    });

    // Escape closes modals
    window.addEventListener('keydown', (e) => {
      if (e.key === 'Escape') {
        UI.closeAllModals();
      }
    });

    // Search input filtering
    const searchInput = document.getElementById('globalSearchInput');
    searchInput.addEventListener('input', (e) => {
      state.searchQuery = e.target.value.toLowerCase().trim();
      renderCurrentFilteredView();
    });

    // Back buttons
    document.getElementById('btnBackToProjects').addEventListener('click', () => navigateTo('projects'));
    document.getElementById('btnBackToReleases').addEventListener('click', () => navigateTo('releases'));
    document.getElementById('btnBackToDatabases').addEventListener('click', () => navigateTo('databases'));

    // New Item buttons
    document.getElementById('btnNewProject').addEventListener('click', () => openNewItemModal('project'));
    document.getElementById('btnNewProjectEmpty').addEventListener('click', () => openNewItemModal('project'));

    document.getElementById('btnNewRelease').addEventListener('click', () => openNewItemModal('release'));
    document.getElementById('btnNewReleaseEmpty').addEventListener('click', () => openNewItemModal('release'));

    document.getElementById('btnNewDatabase').addEventListener('click', () => openNewItemModal('database'));
    document.getElementById('btnNewDatabaseEmpty').addEventListener('click', () => openNewItemModal('database'));

    // Script Forms & Actions
    document.getElementById('btnNewScript').addEventListener('click', () => openNewScriptModal());
    document.getElementById('btnNewScriptEmpty').addEventListener('click', () => openNewScriptModal());

    // Script Form dynamic line counter
    const scriptTextarea = document.getElementById('scriptFormContent');
    scriptTextarea.addEventListener('input', () => {
      const lines = scriptTextarea.value.split('\n').length;
      document.getElementById('scriptFormStats').textContent = `${lines} ${lines === 1 ? 'line' : 'lines'}`;
    });

    // Forms submission handlers
    document.getElementById('itemForm').addEventListener('submit', handleItemFormSubmit);
    document.getElementById('scriptForm').addEventListener('submit', handleScriptFormSubmit);

    // Copy All to Clipboard
    document.getElementById('btnCopyAllScripts').addEventListener('click', handleCopyAllScripts);

    // Download Script File Modal & Submit
    document.getElementById('btnDownloadScripts').addEventListener('click', openDownloadModal);
    document.getElementById('downloadForm').addEventListener('submit', handleDownloadSubmit);

    // Download Env Input dynamic sync
    const envInput = document.getElementById('downloadEnv');
    const fileInput = document.getElementById('downloadFileName');
    envInput.addEventListener('input', () => {
      if (!fileInput.dataset.manualEdit) {
        fileInput.value = Exporter.generateDefaultFilename(
          state.currentProject?.name,
          state.currentRelease?.name,
          state.currentDatabase?.name,
          envInput.value
        );
      }
    });
    fileInput.addEventListener('input', () => {
      fileInput.dataset.manualEdit = 'true';
    });

    // Backup & Restore
    document.getElementById('btnBackupRestore').addEventListener('click', () => {
      UI.openModal('modalBackup');
    });

    document.getElementById('btnExportJSON').addEventListener('click', handleExportJSON);
    document.getElementById('importFileInput').addEventListener('change', handleImportJSON);

    // Viewer gutter sync scroll
    const codePre = document.querySelector('.code-pre');
    const gutter = document.getElementById('viewerGutter');
    if (codePre && gutter) {
      codePre.addEventListener('scroll', () => {
        gutter.scrollTop = codePre.scrollTop;
      });
    }
  }

  // ----------------- Navigation & View Management -----------------
  function navigateTo(targetView) {
    state.view = targetView;
    state.searchQuery = '';
    const searchInput = document.getElementById('globalSearchInput');
    if (searchInput) searchInput.value = '';

    if (targetView === 'projects') {
      state.currentProject = null;
      state.currentRelease = null;
      state.currentDatabase = null;
      state.scripts = [];
    } else if (targetView === 'releases') {
      state.currentRelease = null;
      state.currentDatabase = null;
      state.scripts = [];
    } else if (targetView === 'databases') {
      state.currentDatabase = null;
      state.scripts = [];
    }

    renderCurrentView();
  }

  async function renderCurrentView() {
    document.querySelectorAll('.view-section').forEach((s) => s.classList.remove('active'));

    UI.renderBreadcrumbs(state, (level) => navigateTo(level));

    if (state.view === 'projects') {
      document.getElementById('viewProjects').classList.add('active');
      await loadProjects();
    } else if (state.view === 'releases') {
      document.getElementById('viewReleases').classList.add('active');
      document.getElementById('releasesTitle').textContent = `${state.currentProject.name} — Releases`;
      await loadReleases();
    } else if (state.view === 'databases') {
      document.getElementById('viewDatabases').classList.add('active');
      document.getElementById('databasesTitle').textContent = `${state.currentRelease.name} — Databases`;
      await loadDatabases();
    } else if (state.view === 'scripts') {
      document.getElementById('viewScripts').classList.add('active');
      document.getElementById('scriptsTitle').textContent = `${state.currentDatabase.name} — Scripts`;
      await loadScripts();
    }
  }

  function renderCurrentFilteredView() {
    const q = state.searchQuery;
    if (state.view === 'projects') {
      const filtered = q ? state.projects.filter((p) => p.name.toLowerCase().includes(q)) : state.projects;
      displayProjects(filtered);
    } else if (state.view === 'releases') {
      const filtered = q
        ? state.releases.filter((r) => r.name.toLowerCase().includes(q) || (r.description && r.description.toLowerCase().includes(q)))
        : state.releases;
      displayReleases(filtered);
    } else if (state.view === 'databases') {
      const filtered = q
        ? state.databases.filter((d) => d.name.toLowerCase().includes(q) || (d.description && d.description.toLowerCase().includes(q)))
        : state.databases;
      displayDatabases(filtered);
    } else if (state.view === 'scripts') {
      const filtered = q
        ? state.scripts.filter((s) => s.name.toLowerCase().includes(q) || (s.description && s.description.toLowerCase().includes(q)))
        : state.scripts;
      displayScripts(filtered);
    }
  }

  // ----------------- Data Loaders -----------------
  async function loadProjects() {
    try {
      state.projects = await DB.getProjects();
      renderCurrentFilteredView();
    } catch (err) {
      console.error(err);
      UI.showToast('Failed to load projects: ' + err.message, 'error');
    }
  }

  async function displayProjects(projects) {
    const countsMap = {};
    for (const p of projects) {
      const rels = await DB.getReleases(p.id);
      countsMap[p.id] = rels.length;
    }

    UI.renderProjects(projects, countsMap, {
      onSelect: (project) => {
        state.currentProject = project;
        state.view = 'releases';
        renderCurrentView();
      },
      onRename: (project) => {
        openEditItemModal('project', project);
      },
      onDelete: (project) => {
        UI.showConfirm(
          'Delete Project',
          `Are you sure you want to delete project "${project.name}"? This will delete all its releases, databases, and scripts.`,
          async () => {
            await DB.deleteProject(project.id);
            UI.showToast(`Project "${project.name}" deleted`, 'info');
            loadProjects();
          }
        );
      }
    });
  }

  async function loadReleases() {
    try {
      state.releases = await DB.getReleases(state.currentProject.id);
      renderCurrentFilteredView();
    } catch (err) {
      console.error(err);
      UI.showToast('Failed to load releases: ' + err.message, 'error');
    }
  }

  async function displayReleases(releases) {
    const countsMap = {};
    for (const r of releases) {
      const dbs = await DB.getDatabases(r.id);
      countsMap[r.id] = dbs.length;
    }

    UI.renderReleases(releases, countsMap, {
      onSelect: (release) => {
        state.currentRelease = release;
        state.view = 'databases';
        renderCurrentView();
      },
      onRename: (release) => {
        openEditItemModal('release', release);
      },
      onDelete: (release) => {
        UI.showConfirm(
          'Delete Release',
          `Are you sure you want to delete release "${release.name}" and all its databases and scripts?`,
          async () => {
            await DB.deleteRelease(release.id);
            UI.showToast(`Release "${release.name}" deleted`, 'info');
            loadReleases();
          }
        );
      }
    });
  }

  async function loadDatabases() {
    try {
      state.databases = await DB.getDatabases(state.currentRelease.id);
      renderCurrentFilteredView();
    } catch (err) {
      console.error(err);
      UI.showToast('Failed to load databases: ' + err.message, 'error');
    }
  }

  async function displayDatabases(databases) {
    const countsMap = {};
    for (const d of databases) {
      const scripts = await DB.getScripts(d.id);
      countsMap[d.id] = scripts.length;
    }

    UI.renderDatabases(databases, countsMap, {
      onSelect: (database) => {
        state.currentDatabase = database;
        state.view = 'scripts';
        renderCurrentView();
      },
      onRename: (database) => {
        openEditItemModal('database', database);
      },
      onDelete: (database) => {
        UI.showConfirm(
          'Delete Database',
          `Are you sure you want to delete database "${database.name}" and all its scripts?`,
          async () => {
            await DB.deleteDatabase(database.id);
            UI.showToast(`Database "${database.name}" deleted`, 'info');
            loadDatabases();
          }
        );
      }
    });
  }

  async function loadScripts() {
    try {
      state.scripts = await DB.getScripts(state.currentDatabase.id);
      renderCurrentFilteredView();
    } catch (err) {
      console.error(err);
      UI.showToast('Failed to load scripts: ' + err.message, 'error');
    }
  }

  function displayScripts(scripts) {
    UI.renderScripts(scripts, {
      onView: (script, orderIndex) => {
        UI.populateScriptViewer(script, orderIndex, {
          onCopy: handleCopySingleScript,
          onEdit: (s) => openEditScriptModal(s),
          onDelete: (s, onSuccess) => handleDeleteScript(s, onSuccess)
        });
      },
      onCopy: handleCopySingleScript,
      onEdit: (script) => openEditScriptModal(script),
      onDelete: (script) => handleDeleteScript(script),
      onReorder: async (orderedIds) => {
        await DB.reorderScripts(state.currentDatabase.id, orderedIds);
        UI.showToast('Order updated', 'info', 1200);
        loadScripts();
      }
    });
  }

  // ----------------- Item Form Modal (Project / Release / Database) -----------------
  function openNewItemModal(type) {
    state.editingItemType = type;
    state.editingItemId = null;

    const titleEl = document.getElementById('itemFormTitle');
    const nameLabel = document.getElementById('itemFormNameLabel');
    const nameInput = document.getElementById('itemFormName');
    const descGroup = document.getElementById('itemFormDescGroup');
    const descInput = document.getElementById('itemFormDesc');

    nameInput.value = '';
    descInput.value = '';

    if (type === 'project') {
      titleEl.textContent = 'Create Project';
      nameLabel.textContent = 'Project Name *';
      nameInput.placeholder = 'e.g. E-Commerce Platform';
      descGroup.style.display = 'none';
    } else if (type === 'release') {
      titleEl.textContent = 'Create Release';
      nameLabel.textContent = 'Release Name *';
      nameInput.placeholder = 'e.g. Release 2.4.0 or Sprint 35';
      descGroup.style.display = 'block';
    } else if (type === 'database') {
      titleEl.textContent = 'Create Database';
      nameLabel.textContent = 'Database Name *';
      nameInput.placeholder = 'e.g. AuthDB, BillingDB, MySQL_Main';
      descGroup.style.display = 'block';
    }

    UI.openModal('modalItemForm');
  }

  function openEditItemModal(type, item) {
    state.editingItemType = type;
    state.editingItemId = item.id;

    const titleEl = document.getElementById('itemFormTitle');
    const nameLabel = document.getElementById('itemFormNameLabel');
    const nameInput = document.getElementById('itemFormName');
    const descGroup = document.getElementById('itemFormDescGroup');
    const descInput = document.getElementById('itemFormDesc');

    nameInput.value = item.name || '';
    descInput.value = item.description || '';

    if (type === 'project') {
      titleEl.textContent = 'Rename Project';
      nameLabel.textContent = 'Project Name *';
      descGroup.style.display = 'none';
    } else if (type === 'release') {
      titleEl.textContent = 'Edit Release';
      nameLabel.textContent = 'Release Name *';
      descGroup.style.display = 'block';
    } else if (type === 'database') {
      titleEl.textContent = 'Edit Database';
      nameLabel.textContent = 'Database Name *';
      descGroup.style.display = 'block';
    }

    UI.openModal('modalItemForm');
  }

  async function handleItemFormSubmit(e) {
    e.preventDefault();
    const nameInput = document.getElementById('itemFormName');
    const descInput = document.getElementById('itemFormDesc');

    const name = nameInput.value.trim();
    const description = descInput.value.trim();

    if (!name) return;

    try {
      if (state.editingItemType === 'project') {
        if (state.editingItemId) {
          await DB.updateProject(state.editingItemId, { name });
          UI.showToast(`Project renamed to "${name}"`);
        } else {
          const newProj = await DB.addProject(name);
          UI.showToast(`Project "${name}" created`);
          state.currentProject = newProj;
          state.view = 'releases';
        }
      } else if (state.editingItemType === 'release') {
        if (state.editingItemId) {
          await DB.updateRelease(state.editingItemId, { name, description });
          UI.showToast(`Release updated to "${name}"`);
        } else {
          const newRel = await DB.addRelease(state.currentProject.id, name, description);
          UI.showToast(`Release "${name}" created`);
          state.currentRelease = newRel;
          state.view = 'databases';
        }
      } else if (state.editingItemType === 'database') {
        if (state.editingItemId) {
          await DB.updateDatabase(state.editingItemId, { name, description });
          UI.showToast(`Database updated to "${name}"`);
        } else {
          const newDb = await DB.addDatabase(state.currentRelease.id, name, description);
          UI.showToast(`Database "${name}" created`);
          state.currentDatabase = newDb;
          state.view = 'scripts';
        }
      }

      UI.closeModal('modalItemForm');
      renderCurrentView();
    } catch (err) {
      console.error(err);
      UI.showToast('Error saving: ' + err.message, 'error');
    }
  }

  // ----------------- Script Form (Add / Edit) -----------------
  function openNewScriptModal() {
    state.editingScriptId = null;
    document.getElementById('scriptFormTitle').textContent = 'Add New Script';
    document.getElementById('scriptFormName').value = '';
    document.getElementById('scriptFormDesc').value = '';
    document.getElementById('scriptFormContent').value = '';
    document.getElementById('scriptFormStats').textContent = '0 lines';
    UI.openModal('modalScriptForm');
  }

  function openEditScriptModal(script) {
    state.editingScriptId = script.id;
    document.getElementById('scriptFormTitle').textContent = 'Edit Script';
    document.getElementById('scriptFormName').value = script.name || '';
    document.getElementById('scriptFormDesc').value = script.description || '';
    document.getElementById('scriptFormContent').value = script.content || '';

    const lines = (script.content || '').split('\n').length;
    document.getElementById('scriptFormStats').textContent = `${lines} ${lines === 1 ? 'line' : 'lines'}`;
    UI.openModal('modalScriptForm');
  }

  async function handleScriptFormSubmit(e) {
    e.preventDefault();
    const name = document.getElementById('scriptFormName').value.trim();
    const desc = document.getElementById('scriptFormDesc').value.trim();
    const content = document.getElementById('scriptFormContent').value;

    if (!name || !content.trim()) {
      UI.showToast('Please enter both a Script Name and SQL content.', 'error');
      return;
    }

    try {
      if (state.editingScriptId) {
        await DB.updateScript(state.editingScriptId, {
          name,
          description: desc,
          content
        });
        UI.showToast(`Script "${name}" updated`);
      } else {
        await DB.addScript(state.currentDatabase.id, name, desc, content);
        UI.showToast(`Script "${name}" added`);
      }

      UI.closeModal('modalScriptForm');
      loadScripts();
    } catch (err) {
      console.error(err);
      UI.showToast('Error saving script: ' + err.message, 'error');
    }
  }

  function handleDeleteScript(script, onSuccess) {
    UI.showConfirm('Delete Script', `Are you sure you want to delete "${script.name}"?`, async () => {
      try {
        await DB.deleteScript(state.currentDatabase.id, script.id);
        UI.showToast(`Script deleted`);
        if (onSuccess) onSuccess();
        loadScripts();
      } catch (err) {
        UI.showToast('Failed to delete script: ' + err.message, 'error');
      }
    });
  }

  // ----------------- Export & Copy Actions -----------------
  async function handleCopySingleScript(script) {
    try {
      await Exporter.copyToClipboard(script.content);
      UI.showToast(`Copied to clipboard`);
    } catch (err) {
      UI.showToast('Failed to copy: ' + err.message, 'error');
    }
  }

  async function handleCopyAllScripts() {
    if (!state.scripts || state.scripts.length === 0) {
      UI.showToast('No scripts to copy in this database.', 'info');
      return;
    }

    try {
      const combined = Exporter.formatCombinedScripts(state.scripts);
      await Exporter.copyToClipboard(combined);
      UI.showToast(`All ${state.scripts.length} scripts copied to clipboard`);
    } catch (err) {
      UI.showToast('Failed to copy scripts: ' + err.message, 'error');
    }
  }

  function openDownloadModal() {
    if (!state.scripts || state.scripts.length === 0) {
      UI.showToast('No scripts to download in this database.', 'info');
      return;
    }

    const envInput = document.getElementById('downloadEnv');
    const fileInput = document.getElementById('downloadFileName');

    envInput.value = '';
    delete fileInput.dataset.manualEdit;

    fileInput.value = Exporter.generateDefaultFilename(
      state.currentProject?.name,
      state.currentRelease?.name,
      state.currentDatabase?.name,
      ''
    );

    UI.openModal('modalDownload');
  }

  function handleDownloadSubmit(e) {
    e.preventDefault();
    const fileInput = document.getElementById('downloadFileName');
    const fileName = fileInput.value.trim();

    if (!fileName) {
      UI.showToast('Please provide a file name.', 'error');
      return;
    }

    try {
      const combined = Exporter.formatCombinedScripts(state.scripts);
      Exporter.downloadFile(fileName, combined);
      UI.closeModal('modalDownload');
      UI.showToast(`Download started`);
    } catch (err) {
      UI.showToast('Download failed: ' + err.message, 'error');
    }
  }

  // ----------------- Backup / Restore JSON -----------------
  async function handleExportJSON() {
    try {
      const backup = await DB.exportAllData();
      const jsonStr = JSON.stringify(backup, null, 2);
      const filename = `DbScriptManager_Backup_${new Date().toISOString().slice(0, 10)}.json`;
      Exporter.downloadFile(filename, jsonStr, 'application/json');
      UI.showToast('Backup file exported');
    } catch (err) {
      UI.showToast('Export failed: ' + err.message, 'error');
    }
  }

  async function handleImportJSON(e) {
    const file = e.target.files[0];
    if (!file) return;

    const reader = new FileReader();
    reader.onload = async (evt) => {
      try {
        const data = JSON.parse(evt.target.result);
        UI.showConfirm(
          'Restore Database Backup',
          'Importing this file will replace all existing projects and scripts in this browser. Are you sure you want to proceed?',
          async () => {
            await DB.importAllData(data);
            UI.closeAllModals();
            UI.showToast('Database restored successfully');
            navigateTo('projects');
          },
          'Import & Replace'
        );
      } catch (err) {
        UI.showToast('Invalid backup file: ' + err.message, 'error');
      }
    };
    reader.readAsText(file);
    e.target.value = '';
  }

  if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', init);
  } else {
    init();
  }
})();
