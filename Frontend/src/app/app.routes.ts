import { Routes } from '@angular/router';

/**
 * Application Routes
 *
 * NOTE (Phase 1.3.2):
 * - Root redirect (`''` -> `'dashboard'`) is strictly preview-only for Private Layout verification.
 * - Private Layout routes are unguarded layout-preview routes until Authentication (`AuthService`)
 *   and route guards (`authGuard`, `permissionGuard`) are implemented.
 * - `/auth/login` and `/error` are intentionally deferred because Public Layout and authentication
 *   are outside Phase 1.3.2 scope.
 * - Unknown URLs (`**`) resolve to `'not-found'`.
 */
export const routes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    redirectTo: 'dashboard',
  },
  {
    path: '',
    loadComponent: () =>
      import('@layout/private/private-layout.component').then((m) => m.PrivateLayoutComponent),
    children: [
      {
        path: 'dashboard',
        loadComponent: () =>
          import('@shared/components/feature-placeholder/feature-placeholder.component').then(
            (m) => m.FeaturePlaceholderComponent,
          ),
        data: { moduleName: 'Dashboard & Analytics', groupName: 'Workspace' },
        title: 'Dashboard & Analytics — EnterpriseManagement',
      },
      {
        path: 'employees',
        loadComponent: () =>
          import('@shared/components/feature-placeholder/feature-placeholder.component').then(
            (m) => m.FeaturePlaceholderComponent,
          ),
        data: { moduleName: 'Employee Management', groupName: 'Organization' },
        title: 'Employee Management — EnterpriseManagement',
      },
      {
        path: 'projects',
        loadComponent: () =>
          import('@shared/components/feature-placeholder/feature-placeholder.component').then(
            (m) => m.FeaturePlaceholderComponent,
          ),
        data: { moduleName: 'Project Management', groupName: 'Projects & Work' },
        title: 'Project Management — EnterpriseManagement',
      },
      {
        path: 'tasks',
        loadComponent: () =>
          import('@shared/components/feature-placeholder/feature-placeholder.component').then(
            (m) => m.FeaturePlaceholderComponent,
          ),
        data: { moduleName: 'Task Management', groupName: 'Projects & Work' },
        title: 'Task Management — EnterpriseManagement',
      },
      {
        path: 'invoices',
        loadComponent: () =>
          import('@shared/components/feature-placeholder/feature-placeholder.component').then(
            (m) => m.FeaturePlaceholderComponent,
          ),
        data: { moduleName: 'Invoice Management', groupName: 'Finance' },
        title: 'Invoice Management — EnterpriseManagement',
      },
      {
        path: 'payments',
        loadComponent: () =>
          import('@shared/components/feature-placeholder/feature-placeholder.component').then(
            (m) => m.FeaturePlaceholderComponent,
          ),
        data: { moduleName: 'Payment Management', groupName: 'Finance' },
        title: 'Payment Management — EnterpriseManagement',
      },
      {
        path: 'reports',
        loadComponent: () =>
          import('@shared/components/feature-placeholder/feature-placeholder.component').then(
            (m) => m.FeaturePlaceholderComponent,
          ),
        data: { moduleName: 'Reports & Analytics', groupName: 'Intelligence' },
        title: 'Reports & Analytics — EnterpriseManagement',
      },
      {
        path: 'ai-assistant',
        loadComponent: () =>
          import('@shared/components/feature-placeholder/feature-placeholder.component').then(
            (m) => m.FeaturePlaceholderComponent,
          ),
        data: { moduleName: 'AI Business Assistant', groupName: 'Intelligence' },
        title: 'AI Business Assistant — EnterpriseManagement',
      },
      {
        path: 'admin/users',
        loadComponent: () =>
          import('@shared/components/feature-placeholder/feature-placeholder.component').then(
            (m) => m.FeaturePlaceholderComponent,
          ),
        data: { moduleName: 'Authentication & User Management', groupName: 'Administration' },
        title: 'User Management — EnterpriseManagement',
      },
      {
        path: 'settings',
        loadComponent: () =>
          import('@shared/components/feature-placeholder/feature-placeholder.component').then(
            (m) => m.FeaturePlaceholderComponent,
          ),
        data: { moduleName: 'Application Settings', groupName: 'Administration' },
        title: 'Application Settings — EnterpriseManagement',
      },
      {
        path: 'not-found',
        loadComponent: () =>
          import('@shared/components/feature-placeholder/feature-placeholder.component').then(
            (m) => m.FeaturePlaceholderComponent,
          ),
        data: { moduleName: 'Page Not Found', groupName: 'Application', isNotFound: true },
        title: 'Page Not Found — EnterpriseManagement',
      },
    ],
  },
  {
    path: '**',
    redirectTo: 'not-found',
  },
];
