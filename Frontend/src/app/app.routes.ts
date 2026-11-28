import { Routes } from '@angular/router';

/**
 * Application Routes
 *
 * NOTE (Phase 1.3.5):
 * - Root entry (`''`) defaults to `/auth/login` inside `PublicLayoutComponent`.
 * - `/auth/login`, `/not-found`, and `/error` currently render via the reusable
 *   `FeaturePlaceholderComponent` until Login UI, Authentication, and dedicated
 *   error views are implemented in their respective roadmap phases.
 * - Private Layout routes remain unguarded layout-preview routes until
 *   Authentication (`AuthService`) and route guards (`authGuard`, `permissionGuard`)
 *   are implemented.
 */
export const routes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    redirectTo: 'auth/login',
  },
  {
    path: 'auth',
    loadComponent: () =>
      import('@layout/public/public-layout.component').then((m) => m.PublicLayoutComponent),
    children: [
      {
        path: '',
        pathMatch: 'full',
        redirectTo: 'login',
      },
      {
        path: 'login',
        loadComponent: () =>
          import('@shared/components/feature-placeholder/feature-placeholder.component').then(
            (m) => m.FeaturePlaceholderComponent,
          ),
        data: { moduleName: 'Sign In', groupName: 'Authentication' },
        title: 'Sign In — EnterpriseManagement',
      },
    ],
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
    ],
  },
  {
    path: 'not-found',
    loadComponent: () =>
      import('@layout/public/public-layout.component').then((m) => m.PublicLayoutComponent),
    children: [
      {
        path: '',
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
    path: 'error',
    loadComponent: () =>
      import('@layout/public/public-layout.component').then((m) => m.PublicLayoutComponent),
    children: [
      {
        path: '',
        loadComponent: () =>
          import('@shared/components/feature-placeholder/feature-placeholder.component').then(
            (m) => m.FeaturePlaceholderComponent,
          ),
        data: { moduleName: 'Application Error', groupName: 'Application' },
        title: 'Application Error — EnterpriseManagement',
      },
    ],
  },
  {
    path: '**',
    redirectTo: 'not-found',
  },
];
