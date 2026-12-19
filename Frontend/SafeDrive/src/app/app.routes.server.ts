import {
  RenderMode,
  ServerRoute
} from '@angular/ssr';

export const serverRoutes: ServerRoute[] = [
  {
    path: 'admin',
    renderMode: RenderMode.Client
  },
  {
    path: 'admin/**',
    renderMode: RenderMode.Client
  },
  {
    path: 'safety',
    renderMode: RenderMode.Client
  },
  {
    path: 'safety/**',
    renderMode: RenderMode.Client
  },
  {
    path: 'driver',
    renderMode: RenderMode.Client
  },
  {
    path: 'driver/**',
    renderMode: RenderMode.Client
  },
  {
    path: 'profile',
    renderMode: RenderMode.Client
  },
  {
  path: 'contact',
  renderMode: RenderMode.Client
},
  {
    path: 'change-password',
    renderMode: RenderMode.Client
  },
  {
    path: '**',
    renderMode: RenderMode.Server
  }
];