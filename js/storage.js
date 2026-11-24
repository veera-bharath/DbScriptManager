/**
 * Storage Engine using IndexedDB for DbScriptManager
 * Supports full offline persistence with cascading deletes and JSON backup/restore.
 */
const DB_NAME = 'DbScriptManagerDB';
const DB_VERSION = 1;

let dbInstance = null;

function generateId() {
  return 'id_' + Date.now().toString(36) + '_' + Math.random().toString(36).substr(2, 7);
}

function openDB() {
  if (dbInstance) return Promise.resolve(dbInstance);

  return new Promise((resolve, reject) => {
    const request = indexedDB.open(DB_NAME, DB_VERSION);

    request.onupgradeneeded = (event) => {
      const db = event.target.result;

      // Projects Store
      if (!db.objectStoreNames.contains('projects')) {
        db.createObjectStore('projects', { keyPath: 'id' });
      }

      // Releases Store
      if (!db.objectStoreNames.contains('releases')) {
        const releaseStore = db.createObjectStore('releases', { keyPath: 'id' });
        releaseStore.createIndex('projectId', 'projectId', { unique: false });
      }

      // Databases Store
      if (!db.objectStoreNames.contains('databases')) {
        const databaseStore = db.createObjectStore('databases', { keyPath: 'id' });
        databaseStore.createIndex('releaseId', 'releaseId', { unique: false });
      }

      // Scripts Store
      if (!db.objectStoreNames.contains('scripts')) {
        const scriptStore = db.createObjectStore('scripts', { keyPath: 'id' });
        scriptStore.createIndex('dbId', 'dbId', { unique: false });
        scriptStore.createIndex('order', 'order', { unique: false });
      }
    };

    request.onsuccess = (event) => {
      dbInstance = event.target.result;
      resolve(dbInstance);
    };

    request.onerror = (event) => {
      console.error('IndexedDB open error:', event.target.error);
      reject(event.target.error);
    };
  });
}

function tx(storeNames, mode = 'readonly') {
  return openDB().then((db) => {
    const transaction = db.transaction(storeNames, mode);
    return transaction;
  });
}

// ----------------- PROJECTS -----------------
async function getProjects() {
  const transaction = await tx(['projects']);
  const store = transaction.objectStore('projects');
  return new Promise((resolve, reject) => {
    const request = store.getAll();
    request.onsuccess = () => {
      // Sort projects by createdAt ascending or updatedAt descending
      const list = request.result || [];
      list.sort((a, b) => (b.updatedAt || b.createdAt) - (a.updatedAt || a.createdAt));
      resolve(list);
    };
    request.onerror = () => reject(request.error);
  });
}

async function addProject(name) {
  const transaction = await tx(['projects'], 'readwrite');
  const store = transaction.objectStore('projects');
  const project = {
    id: generateId(),
    name: name.trim(),
    createdAt: Date.now(),
    updatedAt: Date.now()
  };
  return new Promise((resolve, reject) => {
    const request = store.add(project);
    request.onsuccess = () => resolve(project);
    request.onerror = () => reject(request.error);
  });
}

async function updateProject(id, updates) {
  const transaction = await tx(['projects'], 'readwrite');
  const store = transaction.objectStore('projects');
  return new Promise((resolve, reject) => {
    const getReq = store.get(id);
    getReq.onsuccess = () => {
      const project = getReq.result;
      if (!project) return reject(new Error('Project not found'));
      Object.assign(project, updates, { updatedAt: Date.now() });
      const putReq = store.put(project);
      putReq.onsuccess = () => resolve(project);
      putReq.onerror = () => reject(putReq.error);
    };
    getReq.onerror = () => reject(getReq.error);
  });
}

async function deleteProject(projectId) {
  // Cascading delete: project -> releases -> databases -> scripts
  const releases = await getReleases(projectId);
  for (const rel of releases) {
    await deleteRelease(rel.id);
  }

  const transaction = await tx(['projects'], 'readwrite');
  const store = transaction.objectStore('projects');
  return new Promise((resolve, reject) => {
    const request = store.delete(projectId);
    request.onsuccess = () => resolve(true);
    request.onerror = () => reject(request.error);
  });
}

// ----------------- RELEASES -----------------
async function getReleases(projectId) {
  const transaction = await tx(['releases']);
  const store = transaction.objectStore('releases');
  const index = store.index('projectId');
  return new Promise((resolve, reject) => {
    const request = index.getAll(projectId);
    request.onsuccess = () => {
      const list = request.result || [];
      list.sort((a, b) => a.createdAt - b.createdAt);
      resolve(list);
    };
    request.onerror = () => reject(request.error);
  });
}

async function addRelease(projectId, name, description = '') {
  const transaction = await tx(['releases'], 'readwrite');
  const store = transaction.objectStore('releases');
  const release = {
    id: generateId(),
    projectId,
    name: name.trim(),
    description: description.trim(),
    createdAt: Date.now(),
    updatedAt: Date.now()
  };
  return new Promise((resolve, reject) => {
    const request = store.add(release);
    request.onsuccess = () => resolve(release);
    request.onerror = () => reject(request.error);
  });
}

async function updateRelease(id, updates) {
  const transaction = await tx(['releases'], 'readwrite');
  const store = transaction.objectStore('releases');
  return new Promise((resolve, reject) => {
    const getReq = store.get(id);
    getReq.onsuccess = () => {
      const item = getReq.result;
      if (!item) return reject(new Error('Release not found'));
      Object.assign(item, updates, { updatedAt: Date.now() });
      const putReq = store.put(item);
      putReq.onsuccess = () => resolve(item);
      putReq.onerror = () => reject(putReq.error);
    };
    getReq.onerror = () => reject(getReq.error);
  });
}

async function deleteRelease(releaseId) {
  // Cascading delete: release -> databases -> scripts
  const databases = await getDatabases(releaseId);
  for (const db of databases) {
    await deleteDatabase(db.id);
  }

  const transaction = await tx(['releases'], 'readwrite');
  const store = transaction.objectStore('releases');
  return new Promise((resolve, reject) => {
    const request = store.delete(releaseId);
    request.onsuccess = () => resolve(true);
    request.onerror = () => reject(request.error);
  });
}

// ----------------- DATABASES -----------------
async function getDatabases(releaseId) {
  const transaction = await tx(['databases']);
  const store = transaction.objectStore('databases');
  const index = store.index('releaseId');
  return new Promise((resolve, reject) => {
    const request = index.getAll(releaseId);
    request.onsuccess = () => {
      const list = request.result || [];
      list.sort((a, b) => a.createdAt - b.createdAt);
      resolve(list);
    };
    request.onerror = () => reject(request.error);
  });
}

async function addDatabase(releaseId, name, description = '') {
  const transaction = await tx(['databases'], 'readwrite');
  const store = transaction.objectStore('databases');
  const database = {
    id: generateId(),
    releaseId,
    name: name.trim(),
    description: description.trim(),
    createdAt: Date.now(),
    updatedAt: Date.now()
  };
  return new Promise((resolve, reject) => {
    const request = store.add(database);
    request.onsuccess = () => resolve(database);
    request.onerror = () => reject(request.error);
  });
}

async function updateDatabase(id, updates) {
  const transaction = await tx(['databases'], 'readwrite');
  const store = transaction.objectStore('databases');
  return new Promise((resolve, reject) => {
    const getReq = store.get(id);
    getReq.onsuccess = () => {
      const item = getReq.result;
      if (!item) return reject(new Error('Database not found'));
      Object.assign(item, updates, { updatedAt: Date.now() });
      const putReq = store.put(item);
      putReq.onsuccess = () => resolve(item);
      putReq.onerror = () => reject(putReq.error);
    };
    getReq.onerror = () => reject(getReq.error);
  });
}

async function deleteDatabase(dbId) {
  // Cascading delete: database -> scripts
  const scripts = await getScripts(dbId);
  for (const s of scripts) {
    await deleteScriptDirect(s.id);
  }

  const transaction = await tx(['databases'], 'readwrite');
  const store = transaction.objectStore('databases');
  return new Promise((resolve, reject) => {
    const request = store.delete(dbId);
    request.onsuccess = () => resolve(true);
    request.onerror = () => reject(request.error);
  });
}

// ----------------- SCRIPTS -----------------
async function getScripts(dbId) {
  const transaction = await tx(['scripts']);
  const store = transaction.objectStore('scripts');
  const index = store.index('dbId');
  return new Promise((resolve, reject) => {
    const request = index.getAll(dbId);
    request.onsuccess = () => {
      const list = request.result || [];
      list.sort((a, b) => a.order - b.order);
      resolve(list);
    };
    request.onerror = () => reject(request.error);
  });
}

async function addScript(dbId, name, description = '', content = '') {
  const existing = await getScripts(dbId);
  const nextOrder = existing.length > 0 ? Math.max(...existing.map((s) => s.order || 0)) + 1 : 1;

  const transaction = await tx(['scripts'], 'readwrite');
  const store = transaction.objectStore('scripts');
  const script = {
    id: generateId(),
    dbId,
    order: nextOrder,
    name: name.trim(),
    description: description.trim(),
    content: content,
    createdAt: Date.now(),
    updatedAt: Date.now()
  };

  return new Promise((resolve, reject) => {
    const request = store.add(script);
    request.onsuccess = () => resolve(script);
    request.onerror = () => reject(request.error);
  });
}

async function updateScript(id, updates) {
  const transaction = await tx(['scripts'], 'readwrite');
  const store = transaction.objectStore('scripts');
  return new Promise((resolve, reject) => {
    const getReq = store.get(id);
    getReq.onsuccess = () => {
      const item = getReq.result;
      if (!item) return reject(new Error('Script not found'));
      Object.assign(item, updates, { updatedAt: Date.now() });
      const putReq = store.put(item);
      putReq.onsuccess = () => resolve(item);
      putReq.onerror = () => reject(putReq.error);
    };
    getReq.onerror = () => reject(getReq.error);
  });
}

async function deleteScriptDirect(id) {
  const transaction = await tx(['scripts'], 'readwrite');
  const store = transaction.objectStore('scripts');
  return new Promise((resolve, reject) => {
    const request = store.delete(id);
    request.onsuccess = () => resolve(true);
    request.onerror = () => reject(request.error);
  });
}

async function deleteScript(dbId, id) {
  await deleteScriptDirect(id);
  // Re-normalize order
  const remaining = await getScripts(dbId);
  const transaction = await tx(['scripts'], 'readwrite');
  const store = transaction.objectStore('scripts');
  return new Promise((resolve, reject) => {
    remaining.forEach((s, idx) => {
      s.order = idx + 1;
      store.put(s);
    });
    transaction.oncomplete = () => resolve(true);
    transaction.onerror = () => reject(transaction.error);
  });
}

async function reorderScripts(dbId, orderedScriptIds) {
  const scripts = await getScripts(dbId);
  const scriptMap = new Map(scripts.map((s) => [s.id, s]));

  const transaction = await tx(['scripts'], 'readwrite');
  const store = transaction.objectStore('scripts');

  return new Promise((resolve, reject) => {
    orderedScriptIds.forEach((id, index) => {
      const script = scriptMap.get(id);
      if (script) {
        script.order = index + 1;
        script.updatedAt = Date.now();
        store.put(script);
      }
    });

    transaction.oncomplete = () => resolve(true);
    transaction.onerror = () => reject(transaction.error);
  });
}

// ----------------- BACKUP & RESTORE -----------------
async function exportAllData() {
  const [projects, releases, databases, scripts] = await Promise.all([
    new Promise((resolve, reject) => {
      tx(['projects']).then((t) => {
        const req = t.objectStore('projects').getAll();
        req.onsuccess = () => resolve(req.result || []);
        req.onerror = () => reject(req.error);
      });
    }),
    new Promise((resolve, reject) => {
      tx(['releases']).then((t) => {
        const req = t.objectStore('releases').getAll();
        req.onsuccess = () => resolve(req.result || []);
        req.onerror = () => reject(req.error);
      });
    }),
    new Promise((resolve, reject) => {
      tx(['databases']).then((t) => {
        const req = t.objectStore('databases').getAll();
        req.onsuccess = () => resolve(req.result || []);
        req.onerror = () => reject(req.error);
      });
    }),
    new Promise((resolve, reject) => {
      tx(['scripts']).then((t) => {
        const req = t.objectStore('scripts').getAll();
        req.onsuccess = () => resolve(req.result || []);
        req.onerror = () => reject(req.error);
      });
    })
  ]);

  return {
    version: 1,
    exportedAt: new Date().toISOString(),
    data: { projects, releases, databases, scripts }
  };
}

async function importAllData(backupData) {
  if (!backupData || !backupData.data) {
    throw new Error('Invalid backup file structure.');
  }

  const { projects = [], releases = [], databases = [], scripts = [] } = backupData.data;

  const transaction = await tx(['projects', 'releases', 'databases', 'scripts'], 'readwrite');
  const pStore = transaction.objectStore('projects');
  const rStore = transaction.objectStore('releases');
  const dStore = transaction.objectStore('databases');
  const sStore = transaction.objectStore('scripts');

  // Clear existing
  pStore.clear();
  rStore.clear();
  dStore.clear();
  sStore.clear();

  // Populate
  projects.forEach((item) => pStore.add(item));
  releases.forEach((item) => rStore.add(item));
  databases.forEach((item) => dStore.add(item));
  scripts.forEach((item) => sStore.add(item));

  return new Promise((resolve, reject) => {
    transaction.oncomplete = () => resolve(true);
    transaction.onerror = () => reject(transaction.error);
  });
}

window.DB = {
  openDB,
  getProjects,
  addProject,
  updateProject,
  deleteProject,
  getReleases,
  addRelease,
  updateRelease,
  deleteRelease,
  getDatabases,
  addDatabase,
  updateDatabase,
  deleteDatabase,
  getScripts,
  addScript,
  updateScript,
  deleteScript,
  reorderScripts,
  exportAllData,
  importAllData
};
