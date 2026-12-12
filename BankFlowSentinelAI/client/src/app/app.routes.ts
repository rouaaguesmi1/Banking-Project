import { Routes } from '@angular/router';
import { homeRedirect, requireRole, signedOutOnly } from './core/auth/auth.guard';

export const routes: Routes = [
  {
    path: 'login',
    title: 'Sign in',
    canActivate: [signedOutOnly],
    loadComponent: () => import('./features/auth/login/login.component').then((m) => m.LoginComponent),
  },
  {
    path: 'register',
    title: 'Create your login',
    canActivate: [signedOutOnly],
    loadComponent: () => import('./features/auth/register/register.component').then((m) => m.RegisterComponent),
  },
  {
    path: '',
    loadComponent: () => import('./layout/shell.component').then((m) => m.ShellComponent),
    children: [
      { path: '', pathMatch: 'full', canActivate: [homeRedirect], children: [] },
      {
        path: 'overview',
        title: 'Overview',
        canActivate: [requireRole('Customer')],
        loadComponent: () => import('./features/dashboard/dashboard.component').then((m) => m.DashboardComponent),
      },
      {
        path: 'accounts/open',
        title: 'Open an account',
        canActivate: [requireRole('Customer')],
        loadComponent: () =>
          import('./features/accounts/open-account/open-account.component').then((m) => m.OpenAccountComponent),
      },
      {
        path: 'accounts/:id',
        title: 'Account',
        canActivate: [requireRole('Customer')],
        loadComponent: () =>
          import('./features/accounts/account-detail/account-detail.component').then((m) => m.AccountDetailComponent),
      },
      {
        path: 'send',
        title: 'Send money',
        canActivate: [requireRole('Customer')],
        loadComponent: () => import('./features/payments/send-money/send-money.component').then((m) => m.SendMoneyComponent),
      },
      {
        path: 'payments',
        title: 'Payments',
        canActivate: [requireRole('Customer')],
        loadComponent: () =>
          import('./features/payments/payment-list/payment-list.component').then((m) => m.PaymentListComponent),
      },
      {
        path: 'ask',
        title: 'Ask about your money',
        canActivate: [requireRole('Customer')],
        loadComponent: () => import('./features/assistant/assistant.component').then((m) => m.AssistantComponent),
      },
      {
        path: 'review',
        title: 'Review queue',
        canActivate: [requireRole('Analyst')],
        loadComponent: () => import('./features/fraud/review-queue/review-queue.component').then((m) => m.ReviewQueueComponent),
      },
      {
        path: 'review/:id',
        title: 'Held payment',
        canActivate: [requireRole('Analyst')],
        loadComponent: () => import('./features/fraud/fraud-case/fraud-case.component').then((m) => m.FraudCaseComponent),
      },
      {
        path: 'audit',
        title: 'Audit log',
        canActivate: [requireRole('Analyst')],
        loadComponent: () => import('./features/audit/audit-log.component').then((m) => m.AuditLogComponent),
      },
    ],
  },
  { path: '**', redirectTo: '' },
];
