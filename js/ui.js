/**
 * UI Renderer & Interactions for DbScriptManager
 * YouTube Modern Web Design System Implementation
 */

const YT_ICONS = {
  project: `<svg viewBox="0 0 24 24" width="22" height="22" fill="currentColor"><path d="M10 4H4c-1.1 0-1.99.9-1.99 2L2 18c0 1.1.9 2 2 2h16c1.1 0 2-.9 2-2V8c0-1.1-.9-2-2-2h-8l-2-2z"/></svg>`,
  release: `<svg viewBox="0 0 24 24" width="22" height="22" fill="currentColor"><path d="M12 2l3.09 6.26L22 9.27l-5 4.87 1.18 6.88L12 17.77l-6.18 3.25L7 14.14 2 9.27l6.91-1.01L12 2z"/></svg>`,
  database: `<svg viewBox="0 0 24 24" width="22" height="22" fill="currentColor"><path d="M12 2C6.48 2 2 3.34 2 5v14c0 1.66 4.48 3 10 3s10-1.34 10-3V5c0-1.66-4.48-3-10-3zm0 2c4.42 0 8 1.07 8 2s-3.58 2-8 2-8-1.07-8-2 3.58-2 8-2zm-8 4.77C5.35 9.4 8.44 10 12 10s6.65-.6 8-1.23V11c0 .93-3.58 2-8 2s-8-1.07-8-2V8.77zm0 4.5C5.35 13.9 8.44 14.5 12 14.5s6.65-.6 8-1.23V15.5c0 .93-3.58 2-8 2s-8-1.07-8-2v-2.23zm0 4.5C5.35 18.4 8.44 19 12 19s6.65-.6 8-1.23V20c0 .93-3.58 2-8 2s-8-1.07-8-2v-2.23z"/></svg>`,
  script: `<svg viewBox="0 0 24 24" width="18" height="18" fill="currentColor"><path d="M14 2H6c-1.1 0-1.99.9-1.99 2L4 20c0 1.1.89 2 1.99 2H18c1.1 0 2-.9 2-2V8l-6-6zm2 16H8v-2h8v2zm0-4H8v-2h8v2zm-3-5V3.5L18.5 9H13z"/></svg>`,
  grip: `<svg viewBox="0 0 24 24" width="16" height="16" fill="currentColor"><path d="M11 18c0 1.1-.9 2-2 2s-2-.9-2-2 .9-2 2-2 2 .9 2 2zm-2-8c-1.1 0-2 .9-2 2s.9 2 2 2 2-.9 2-2-.9-2-2-2zm0-6c-1.1 0-2 .9-2 2s.9 2 2 2 2-.9 2-2-.9-2-2-2zm6 4c1.1 0 2-.9 2-2s-.9-2-2-2-2 .9-2 2 .9 2 2 2zm0 2c-1.1 0-2 .9-2 2s.9 2 2 2 2-.9 2-2-.9-2-2-2zm0 6c-1.1 0-2 .9-2 2s.9 2 2 2 2-.9 2-2-.9-2-2-2z"/></svg>`,
  edit: `<svg viewBox="0 0 24 24" width="16" height="16" fill="currentColor"><path d="M3 17.25V21h3.75L17.81 9.94l-3.75-3.75L3 17.25zM20.71 7.04c.39-.39.39-1.02 0-1.41l-2.34-2.34c-.39-.39-1.02-.39-1.41 0l-1.83 1.83 3.75 3.75 1.83-1.83z"/></svg>`,
  delete: `<svg viewBox="0 0 24 24" width="16" height="16" fill="currentColor"><path d="M6 19c0 1.1.9 2 2 2h8c1.1 0 2-.9 2-2V7H6v12zM19 4h-3.5l-1-1h-5l-1 1H5v2h14V4z"/></svg>`,
  copy: `<svg viewBox="0 0 24 24" width="16" height="16" fill="currentColor"><path d="M16 1H4c-1.1 0-2 .9-2 2v14h2V3h12V1zm3 4H8c-1.1 0-2 .9-2 2v14c0 1.1.9 2 2 2h11c1.1 0 2-.9 2-2V7c0-1.1-.9-2-2-2zm0 16H8V7h11v14z"/></svg>`,
  check: `<svg viewBox="0 0 24 24" width="16" height="16" fill="currentColor"><path d="M9 16.17L4.83 12l-1.42 1.41L9 19 21 7l-1.41-1.41z"/></svg>`,
  sun: `<svg viewBox="0 0 24 24" width="20" height="20" fill="currentColor"><path d="M12 7c-2.76 0-5 2.24-5 5s2.24 5 5 5 5-2.24 5-5-2.24-5-5-5zM2 13h2c.55 0 1-.45 1-1s-.45-1-1-1H2c-.55 0-1 .45-1 1s.45 1 1 1zm18 0h2c.55 0 1-.45 1-1s-.45-1-1-1h-2c-.55 0-1 .45-1 1s.45 1 1 1zM11 2v2c0 .55.45 1 1 1s1-.45 1-1V2c0-.55-.45-1-1-1s-1 .45-1 1zm0 18v2c0 .55.45 1 1 1s1-.45 1-1v-2c0-.55-.45-1-1-1s-1 .45-1 1zM5.99 4.58c-.39-.39-1.03-.39-1.41 0s-.39 1.03 0 1.41l1.06 1.06c.39.39 1.03.39 1.41 0s.39-1.03 0-1.41L5.99 4.58zm12.37 12.37c-.39-.39-1.03-.39-1.41 0s-.39 1.03 0 1.41l1.06 1.06c.39.39 1.03.39 1.41 0s.39-1.03 0-1.41l-1.06-1.06zm1.06-10.96c.39-.39.39-1.03 0-1.41s-1.03-.39-1.41 0l-1.06 1.06c-.39.39-.39 1.03 0 1.41s1.03.39 1.41 0l1.06-1.06zM7.05 18.36l-1.06 1.06c-.39.39-.39 1.03 0 1.41s1.03.39 1.41 0l1.06-1.06c.39-.39.39-1.03 0-1.41s-1.03-.39-1.41 0z"/></svg>`,
  moon: `<svg viewBox="0 0 24 24" width="20" height="20" fill="currentColor"><path d="M12 3c-4.97 0-9 4.03-9 9s4.03 9 9 9 9-4.03 9-9c0-.46-.04-.92-.1-1.36-.98 1.37-2.58 2.26-4.4 2.26-2.98 0-5.4-2.42-5.4-5.4 0-1.81.89-3.42 2.26-4.4-.44-.06-.9-.1-1.36-.1z"/></svg>`
};

const UI = {
  // Theme Management
  initTheme() {
    const saved = localStorage.getItem('db_script_manager_theme') || 'dark';
    document.body.setAttribute('data-theme', saved);
    this.updateThemeIcon(saved);
  },

  toggleTheme() {
    const current = document.body.getAttribute('data-theme') || 'dark';
    const next = current === 'dark' ? 'light' : 'dark';
    document.body.setAttribute('data-theme', next);
    localStorage.setItem('db_script_manager_theme', next);
    this.updateThemeIcon(next);
  },

  updateThemeIcon(theme) {
    const iconContainer = document.getElementById('themeIcon');
    if (iconContainer) {
      iconContainer.innerHTML = theme === 'dark' ? YT_ICONS.sun : YT_ICONS.moon;
    }
  },

  // Toast Notifications
  showToast(message, type = 'info', duration = 3000) {
    const container = document.getElementById('toastContainer');
    if (!container) return;

    const toast = document.createElement('div');
    toast.className = 'toast';

    toast.innerHTML = `
      <span style="display: flex; align-items: center; color: var(--yt-accent);">${YT_ICONS.check}</span>
      <span>${this.escapeHtml(message)}</span>
    `;

    container.appendChild(toast);

    setTimeout(() => {
      toast.classList.add('toast-exit');
      setTimeout(() => {
        if (toast.parentElement) toast.parentElement.removeChild(toast);
      }, 200);
    }, duration);
  },

  // Modal Handlers
  openModal(modalId) {
    const modal = document.getElementById(modalId);
    if (modal) {
      modal.classList.add('open');
      const firstInput = modal.querySelector('input:not([type="hidden"]), textarea');
      if (firstInput) {
        setTimeout(() => firstInput.focus(), 60);
      }
    }
  },

  closeModal(modalId) {
    const modal = document.getElementById(modalId);
    if (modal) {
      modal.classList.remove('open');
    }
  },

  closeAllModals() {
    document.querySelectorAll('.modal-backdrop.open').forEach((m) => m.classList.remove('open'));
  },

  // Confirmation Modal
  showConfirm(title, message, onConfirm, okText = 'Delete') {
    const modal = document.getElementById('modalConfirm');
    const titleEl = document.getElementById('confirmTitle');
    const msgEl = document.getElementById('confirmMessage');
    const okBtn = document.getElementById('confirmOkBtn');

    titleEl.textContent = title;
    msgEl.textContent = message;
    okBtn.textContent = okText;

    const handler = () => {
      okBtn.removeEventListener('click', handler);
      this.closeModal('modalConfirm');
      if (onConfirm) onConfirm();
    };

    const newBtn = okBtn.cloneNode(true);
    okBtn.parentNode.replaceChild(newBtn, okBtn);
    newBtn.addEventListener('click', handler);

    this.openModal('modalConfirm');
  },

  // Utilities
  escapeHtml(str) {
    if (!str) return '';
    return String(str)
      .replace(/&/g, '&amp;')
      .replace(/</g, '&lt;')
      .replace(/>/g, '&gt;')
      .replace(/"/g, '&quot;')
      .replace(/'/g, '&#039;');
  },

  formatDate(timestamp) {
    if (!timestamp) return '';
    const date = new Date(timestamp);
    return date.toLocaleDateString(undefined, {
      month: 'short',
      day: 'numeric',
      year: 'numeric'
    });
  },

  // Navigation Chips (YouTube Style)
  renderBreadcrumbs(state, onNavigate) {
    const container = document.getElementById('breadcrumbsNav');
    if (!container) return;
    container.innerHTML = '';

    const crumbs = [{ label: 'Projects', level: 'projects' }];

    if (state.currentProject) {
      crumbs.push({ label: state.currentProject.name, level: 'releases' });
    }
    if (state.currentRelease) {
      crumbs.push({ label: state.currentRelease.name, level: 'databases' });
    }
    if (state.currentDatabase) {
      crumbs.push({ label: state.currentDatabase.name, level: 'scripts' });
    }

    crumbs.forEach((crumb, index) => {
      const isLast = index === crumbs.length - 1;

      if (index > 0) {
        const sep = document.createElement('span');
        sep.className = 'chip-separator';
        sep.innerHTML = `<svg viewBox="0 0 24 24" width="16" height="16" fill="currentColor"><path d="M10 6L8.59 7.41 13.17 12l-4.58 4.59L10 18l6-6z"/></svg>`;
        container.appendChild(sep);
      }

      const item = document.createElement('button');
      item.type = 'button';
      item.className = 'chip-crumb' + (isLast ? ' active' : '');
      item.textContent = crumb.label;

      if (!isLast) {
        item.addEventListener('click', () => onNavigate(crumb.level));
      }

      container.appendChild(item);
    });
  },

  // Render Projects Grid (Clean Folder Cards)
  renderProjects(projects, countsMap, callbacks) {
    const grid = document.getElementById('projectsGrid');
    const empty = document.getElementById('projectsEmpty');
    grid.innerHTML = '';

    if (!projects || projects.length === 0) {
      empty.classList.remove('hidden');
      return;
    }
    empty.classList.add('hidden');

    projects.forEach((proj) => {
      const relCount = countsMap[proj.id] || 0;
      const card = document.createElement('div');
      card.className = 'folder-card';

      card.innerHTML = `
        <div>
          <div class="folder-card-top">
            <div class="folder-icon-box">
              ${YT_ICONS.project}
            </div>
            <div class="folder-actions">
              <button class="btn-action rename-btn" title="Rename Project">
                ${YT_ICONS.edit}
              </button>
              <button class="btn-action delete-btn" title="Delete Project">
                ${YT_ICONS.delete}
              </button>
            </div>
          </div>
          <h3 class="folder-title">${this.escapeHtml(proj.name)}</h3>
        </div>
        <div class="folder-footer">
          <span class="folder-count-pill">${relCount} ${relCount === 1 ? 'Release' : 'Releases'}</span>
          <span class="folder-date">${this.formatDate(proj.createdAt)}</span>
        </div>
      `;

      card.addEventListener('click', (e) => {
        if (e.target.closest('.folder-actions')) return;
        callbacks.onSelect(proj);
      });

      card.querySelector('.rename-btn').addEventListener('click', (e) => {
        e.stopPropagation();
        callbacks.onRename(proj);
      });

      card.querySelector('.delete-btn').addEventListener('click', (e) => {
        e.stopPropagation();
        callbacks.onDelete(proj);
      });

      grid.appendChild(card);
    });
  },

  // Render Releases Grid
  renderReleases(releases, countsMap, callbacks) {
    const grid = document.getElementById('releasesGrid');
    const empty = document.getElementById('releasesEmpty');
    grid.innerHTML = '';

    if (!releases || releases.length === 0) {
      empty.classList.remove('hidden');
      return;
    }
    empty.classList.add('hidden');

    releases.forEach((rel) => {
      const dbCount = countsMap[rel.id] || 0;
      const card = document.createElement('div');
      card.className = 'folder-card';

      card.innerHTML = `
        <div>
          <div class="folder-card-top">
            <div class="folder-icon-box">
              ${YT_ICONS.release}
            </div>
            <div class="folder-actions">
              <button class="btn-action rename-btn" title="Edit Release">
                ${YT_ICONS.edit}
              </button>
              <button class="btn-action delete-btn" title="Delete Release">
                ${YT_ICONS.delete}
              </button>
            </div>
          </div>
          <h3 class="folder-title">${this.escapeHtml(rel.name)}</h3>
          ${rel.description ? `<p class="folder-desc">${this.escapeHtml(rel.description)}</p>` : ''}
        </div>
        <div class="folder-footer">
          <span class="folder-count-pill">${dbCount} ${dbCount === 1 ? 'Database' : 'Databases'}</span>
          <span class="folder-date">${this.formatDate(rel.createdAt)}</span>
        </div>
      `;

      card.addEventListener('click', (e) => {
        if (e.target.closest('.folder-actions')) return;
        callbacks.onSelect(rel);
      });

      card.querySelector('.rename-btn').addEventListener('click', (e) => {
        e.stopPropagation();
        callbacks.onRename(rel);
      });

      card.querySelector('.delete-btn').addEventListener('click', (e) => {
        e.stopPropagation();
        callbacks.onDelete(rel);
      });

      grid.appendChild(card);
    });
  },

  // Render Databases Grid
  renderDatabases(databases, countsMap, callbacks) {
    const grid = document.getElementById('databasesGrid');
    const empty = document.getElementById('databasesEmpty');
    grid.innerHTML = '';

    if (!databases || databases.length === 0) {
      empty.classList.remove('hidden');
      return;
    }
    empty.classList.add('hidden');

    databases.forEach((db) => {
      const scriptCount = countsMap[db.id] || 0;
      const card = document.createElement('div');
      card.className = 'folder-card';

      card.innerHTML = `
        <div>
          <div class="folder-card-top">
            <div class="folder-icon-box">
              ${YT_ICONS.database}
            </div>
            <div class="folder-actions">
              <button class="btn-action rename-btn" title="Edit Database">
                ${YT_ICONS.edit}
              </button>
              <button class="btn-action delete-btn" title="Delete Database">
                ${YT_ICONS.delete}
              </button>
            </div>
          </div>
          <h3 class="folder-title">${this.escapeHtml(db.name)}</h3>
          ${db.description ? `<p class="folder-desc">${this.escapeHtml(db.description)}</p>` : ''}
        </div>
        <div class="folder-footer">
          <span class="folder-count-pill">${scriptCount} ${scriptCount === 1 ? 'Script' : 'Scripts'}</span>
          <span class="folder-date">${this.formatDate(db.createdAt)}</span>
        </div>
      `;

      card.addEventListener('click', (e) => {
        if (e.target.closest('.folder-actions')) return;
        callbacks.onSelect(db);
      });

      card.querySelector('.rename-btn').addEventListener('click', (e) => {
        e.stopPropagation();
        callbacks.onRename(db);
      });

      card.querySelector('.delete-btn').addEventListener('click', (e) => {
        e.stopPropagation();
        callbacks.onDelete(db);
      });

      grid.appendChild(card);
    });
  },

  // Render Scripts List (Structured Table Rows with Hover Expand)
  renderScripts(scripts, callbacks) {
    const list = document.getElementById('scriptsList');
    const empty = document.getElementById('scriptsEmpty');
    const container = document.querySelector('.scripts-card-wrapper');
    list.innerHTML = '';

    if (!scripts || scripts.length === 0) {
      empty.classList.remove('hidden');
      container.style.display = 'none';
      return;
    }
    empty.classList.add('hidden');
    container.style.display = 'block';

    scripts.forEach((script, index) => {
      const row = document.createElement('div');
      row.className = 'script-row';
      row.setAttribute('draggable', 'true');
      row.dataset.id = script.id;
      row.dataset.index = index;

      const descHtml = script.description && script.description.trim()
        ? `<div class="script-desc-preview">${this.escapeHtml(script.description)}</div>`
        : '';

      const lineCount = (script.content || '').split('\n').length;

      row.innerHTML = `
        <div class="script-drag-col" title="Drag to reorder sequence">
          <span class="drag-grip-icon">${YT_ICONS.grip}</span>
          <span class="script-index-num">${index + 1}</span>
        </div>
        <div class="script-main-col">
          <div class="script-title-row">
            <span class="script-doc-icon">${YT_ICONS.script}</span>
            <span class="script-name-text">${this.escapeHtml(script.name)}</span>
          </div>
          ${descHtml}
        </div>
        <div class="script-lines-col">
          <span class="size-badge">${lineCount} ${lineCount === 1 ? 'line' : 'lines'}</span>
        </div>
        <div class="script-date-col">
          ${this.formatDate(script.updatedAt || script.createdAt)}
        </div>
        <div class="script-actions-col">
          <button class="btn-action copy-row-btn" title="Copy SQL">
            ${YT_ICONS.copy}
          </button>
          <button class="btn-action edit-row-btn" title="Edit">
            ${YT_ICONS.edit}
          </button>
          <button class="btn-action delete-btn delete-row-btn" title="Delete">
            ${YT_ICONS.delete}
          </button>
        </div>
      `;

      // Click row to view
      row.addEventListener('click', (e) => {
        if (e.target.closest('.script-actions-col') || e.target.closest('.script-drag-col')) return;
        callbacks.onView(script, index + 1);
      });

      // Quick row copy with temporary checkmark animation
      const copyBtn = row.querySelector('.copy-row-btn');
      copyBtn.addEventListener('click', async (e) => {
        e.stopPropagation();
        await callbacks.onCopy(script);
        copyBtn.innerHTML = YT_ICONS.check;
        copyBtn.classList.add('action-success');
        setTimeout(() => {
          copyBtn.innerHTML = YT_ICONS.copy;
          copyBtn.classList.remove('action-success');
        }, 1500);
      });

      row.querySelector('.edit-row-btn').addEventListener('click', (e) => {
        e.stopPropagation();
        callbacks.onEdit(script);
      });

      row.querySelector('.delete-row-btn').addEventListener('click', (e) => {
        e.stopPropagation();
        callbacks.onDelete(script);
      });

      this.attachDragEvents(row, list, callbacks.onReorder);
      list.appendChild(row);
    });
  },

  attachDragEvents(row, list, onReorder) {
    row.addEventListener('dragstart', (e) => {
      row.classList.add('dragging');
      e.dataTransfer.effectAllowed = 'move';
      e.dataTransfer.setData('text/plain', row.dataset.id);
    });

    row.addEventListener('dragend', () => {
      row.classList.remove('dragging');
      list.querySelectorAll('.script-row').forEach((r) => {
        r.classList.remove('drag-over-top', 'drag-over-bottom');
      });
    });

    row.addEventListener('dragover', (e) => {
      e.preventDefault();
      e.dataTransfer.dropEffect = 'move';

      const dragging = list.querySelector('.dragging');
      if (!dragging || dragging === row) return;

      const rect = row.getBoundingClientRect();
      const mid = rect.top + rect.height / 2;

      list.querySelectorAll('.script-row').forEach((r) => {
        r.classList.remove('drag-over-top', 'drag-over-bottom');
      });

      if (e.clientY < mid) {
        row.classList.add('drag-over-top');
      } else {
        row.classList.add('drag-over-bottom');
      }
    });

    row.addEventListener('dragleave', () => {
      row.classList.remove('drag-over-top', 'drag-over-bottom');
    });

    row.addEventListener('drop', (e) => {
      e.preventDefault();
      const dragging = list.querySelector('.dragging');
      if (!dragging || dragging === row) return;

      const rect = row.getBoundingClientRect();
      const mid = rect.top + rect.height / 2;

      if (e.clientY < mid) {
        list.insertBefore(dragging, row);
      } else {
        list.insertBefore(dragging, row.nextSibling);
      }

      row.classList.remove('drag-over-top', 'drag-over-bottom');

      const orderedIds = Array.from(list.querySelectorAll('.script-row')).map((r) => r.dataset.id);
      if (onReorder) {
        onReorder(orderedIds);
      }
    });
  },

  // Setup Script Viewer Modal
  populateScriptViewer(script, orderIndex, callbacks) {
    document.getElementById('viewerBadge').textContent = `#${orderIndex}`;
    document.getElementById('viewerTitle').textContent = script.name;

    const descContainer = document.getElementById('viewerDescContainer');
    const descText = document.getElementById('viewerDescText');
    if (script.description && script.description.trim()) {
      descContainer.style.display = 'block';
      descText.textContent = script.description;
    } else {
      descContainer.style.display = 'none';
    }

    const lines = (script.content || '').split('\n');
    const chars = (script.content || '').length;

    document.getElementById('viewerLinesCount').textContent = `${lines.length} lines`;
    document.getElementById('viewerCharsCount').textContent = `${chars.toLocaleString()} chars`;

    const gutterEl = document.getElementById('viewerGutter');
    const codeEl = document.getElementById('viewerCode');

    if (gutterEl && codeEl) {
      gutterEl.innerHTML = lines.map((_, i) => `<span>${i + 1}</span>`).join('');
      codeEl.textContent = script.content || '-- Empty script';
    }

    const copyBtn = document.getElementById('btnViewerCopy');
    const editBtn = document.getElementById('btnViewerEdit');
    const deleteBtn = document.getElementById('btnViewerDelete');

    const newCopyBtn = copyBtn.cloneNode(true);
    const newEditBtn = editBtn.cloneNode(true);
    const newDeleteBtn = deleteBtn.cloneNode(true);

    copyBtn.parentNode.replaceChild(newCopyBtn, copyBtn);
    editBtn.parentNode.replaceChild(newEditBtn, editBtn);
    deleteBtn.parentNode.replaceChild(newDeleteBtn, deleteBtn);

    newCopyBtn.addEventListener('click', async () => {
      await callbacks.onCopy(script);
      newCopyBtn.innerHTML = `${YT_ICONS.check} <span>Copied!</span>`;
      setTimeout(() => {
        newCopyBtn.innerHTML = `${YT_ICONS.copy} <span>Copy</span>`;
      }, 1500);
    });

    newEditBtn.addEventListener('click', () => {
      UI.closeModal('modalScriptViewer');
      callbacks.onEdit(script);
    });

    newDeleteBtn.addEventListener('click', () => {
      callbacks.onDelete(script, () => {
        UI.closeModal('modalScriptViewer');
      });
    });

    UI.openModal('modalScriptViewer');
  }
};

window.UI = UI;
window.YT_ICONS = YT_ICONS;
