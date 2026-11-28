import {
  faBrain,
  faChartLine,
  faChartPie,
  faCreditCard,
  faFileInvoiceDollar,
  faFolderTree,
  faListCheck,
  faSliders,
  faUsers,
  faUserShield,
} from '@fortawesome/free-solid-svg-icons';
import { NavigationConfig } from '../models/navigation.model';

/**
 * Centralized navigation configuration for the Private Application Shell.
 * Strictly matches the 6 approved navigation groups and 10 approved business modules.
 */
export const PRIVATE_NAVIGATION_GROUPS: NavigationConfig = [
  {
    id: 'workspace',
    header: 'Workspace',
    items: [
      {
        id: 'dashboard',
        label: 'Dashboard & Analytics',
        route: '/dashboard',
        icon: faChartPie,
        secondaryIcon: 'pi pi-chart-pie',
        group: 'workspace',
        visibilityKey: 'dashboard',
      },
    ],
  },
  {
    id: 'organization',
    header: 'Organization',
    items: [
      {
        id: 'employees',
        label: 'Employee Management',
        route: '/employees',
        icon: faUsers,
        secondaryIcon: 'pi pi-users',
        group: 'organization',
        visibilityKey: 'employees',
      },
    ],
  },
  {
    id: 'projects-work',
    header: 'Projects & Work',
    items: [
      {
        id: 'projects',
        label: 'Project Management',
        route: '/projects',
        icon: faFolderTree,
        secondaryIcon: 'pi pi-folder',
        group: 'projects-work',
        visibilityKey: 'projects',
      },
      {
        id: 'tasks',
        label: 'Task Management',
        route: '/tasks',
        icon: faListCheck,
        secondaryIcon: 'pi pi-check-square',
        group: 'projects-work',
        visibilityKey: 'tasks',
      },
    ],
  },
  {
    id: 'finance',
    header: 'Finance',
    items: [
      {
        id: 'invoices',
        label: 'Invoice Management',
        route: '/invoices',
        icon: faFileInvoiceDollar,
        secondaryIcon: 'pi pi-file',
        group: 'finance',
        visibilityKey: 'invoices',
      },
      {
        id: 'payments',
        label: 'Payment Management',
        route: '/payments',
        icon: faCreditCard,
        secondaryIcon: 'pi pi-wallet',
        group: 'finance',
        visibilityKey: 'payments',
      },
    ],
  },
  {
    id: 'intelligence',
    header: 'Intelligence',
    items: [
      {
        id: 'reports',
        label: 'Reports & Analytics',
        route: '/reports',
        icon: faChartLine,
        secondaryIcon: 'pi pi-chart-line',
        group: 'intelligence',
        visibilityKey: 'reports',
      },
      {
        id: 'ai-assistant',
        label: 'AI Business Assistant',
        route: '/ai-assistant',
        icon: faBrain,
        secondaryIcon: 'pi pi-sparkles',
        group: 'intelligence',
        visibilityKey: 'ai-assistant',
      },
    ],
  },
  {
    id: 'administration',
    header: 'Administration',
    items: [
      {
        id: 'user-management',
        label: 'Authentication & User Management',
        route: '/admin/users',
        icon: faUserShield,
        secondaryIcon: 'pi pi-shield',
        group: 'administration',
        visibilityKey: 'user-management',
      },
      {
        id: 'settings',
        label: 'Application Settings',
        route: '/settings',
        icon: faSliders,
        secondaryIcon: 'pi pi-cog',
        group: 'administration',
        visibilityKey: 'settings',
      },
    ],
  },
];
