import { Routes } from '@angular/router';
import { authGuard } from './core/auth.guard';

export const routes: Routes = [
  {
    path: 'login',
    title: 'Sign in · SupportPilot',
    loadComponent: () => import('./auth/login').then((m) => m.Login),
  },
  {
    path: 'register',
    title: 'Create account · SupportPilot',
    loadComponent: () => import('./auth/register').then((m) => m.Register),
  },
  {
    path: '',
    loadComponent: () => import('./shell/shell').then((m) => m.Shell),
    canActivate: [authGuard],
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'documents' },
      {
        path: 'documents',
        title: 'Documents · SupportPilot',
        loadComponent: () => import('./documents/documents').then((m) => m.Documents),
      },
      {
        path: 'site-keys',
        title: 'Site keys · SupportPilot',
        loadComponent: () => import('./site-keys/site-keys').then((m) => m.SiteKeys),
      },
      {
        path: 'order-status',
        title: 'Order status · SupportPilot',
        loadComponent: () => import('./tools/order-tool').then((m) => m.OrderTool),
      },
      {
        path: 'conversations',
        title: 'Conversations · SupportPilot',
        loadComponent: () => import('./conversations/conversations').then((m) => m.Conversations),
      },
      {
        path: 'conversations/:id',
        title: 'Conversation · SupportPilot',
        loadComponent: () =>
          import('./conversations/conversation-detail').then((m) => m.ConversationDetail),
      },
      {
        path: 'usage',
        title: 'Usage · SupportPilot',
        loadComponent: () => import('./usage/usage').then((m) => m.Usage),
      },
      {
        path: 'chat',
        title: 'Test chat · SupportPilot',
        loadComponent: () => import('./chat/test-chat').then((m) => m.TestChat),
      },
    ],
  },
  { path: '**', redirectTo: '' },
];
