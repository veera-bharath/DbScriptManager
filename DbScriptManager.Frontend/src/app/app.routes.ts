import { Routes } from '@angular/router';
import { adminGuard, anySessionGuard, signedInGuard } from './core/auth/auth.guards';
import { Shell } from './layout/shell';

export const routes: Routes = [
  {
    path: 'login',
    title: 'Sign in · DB Script Manager',
    loadComponent: () => import('./features/auth/login.page').then((m) => m.LoginPage)
  },
  {
    path: 'change-password',
    title: 'Change password · DB Script Manager',
    canActivate: [anySessionGuard],
    loadComponent: () => import('./features/auth/change-password.page').then((m) => m.ChangePasswordPage)
  },
  {
    path: '',
    component: Shell,
    canActivate: [signedInGuard],
    children: [
      {
        path: '',
        title: 'Projects · DB Script Manager',
        loadComponent: () => import('./features/projects/projects.page').then((m) => m.ProjectsPage)
      },
      {
        path: 'projects/:projectId',
        title: 'Project · DB Script Manager',
        loadComponent: () => import('./features/projects/project.page').then((m) => m.ProjectPage)
      },
      {
        path: 'releases/:releaseId',
        title: 'Release · DB Script Manager',
        loadComponent: () => import('./features/releases/release.page').then((m) => m.ReleasePage)
      },
      {
        path: 'databases/:databaseId',
        title: 'Scripts · DB Script Manager',
        loadComponent: () => import('./features/scripts/database.page').then((m) => m.DatabasePage)
      },
      {
        path: 'account/api-keys',
        title: 'API keys · DB Script Manager',
        loadComponent: () => import('./features/account/api-keys.page').then((m) => m.ApiKeysPage)
      },
      {
        path: 'admin/users',
        title: 'Users · DB Script Manager',
        canActivate: [adminGuard],
        loadComponent: () => import('./features/admin/users.page').then((m) => m.UsersPage)
      },
      {
        path: 'admin/import',
        title: 'Import · DB Script Manager',
        canActivate: [adminGuard],
        loadComponent: () => import('./features/admin/import.page').then((m) => m.ImportPage)
      },
      {
        path: 'admin/audit',
        title: 'Audit log · DB Script Manager',
        canActivate: [adminGuard],
        loadComponent: () => import('./features/admin/audit.page').then((m) => m.AuditPage)
      }
    ]
  },
  { path: '**', redirectTo: '' }
];
