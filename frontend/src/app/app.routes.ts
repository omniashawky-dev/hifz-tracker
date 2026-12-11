import { Routes } from '@angular/router';
import { authGuard } from './core/auth.guard';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'students' },
  {
    path: 'login',
    loadComponent: () => import('./pages/login.component').then((m) => m.LoginComponent),
  },
  {
    path: 'students',
    canActivate: [authGuard],
    loadComponent: () => import('./pages/students.component').then((m) => m.StudentsComponent),
  },
  {
    path: 'revisions',
    canActivate: [authGuard],
    loadComponent: () => import('./pages/revisions.component').then((m) => m.RevisionsComponent),
  },
  { path: '**', redirectTo: 'students' },
];
