import { Injectable } from '@angular/core';
import { CanActivate, Router, UrlTree } from '@angular/router';

@Injectable({ providedIn: 'root' })
export class CustomerAuthGuard implements CanActivate {
  constructor(private router: Router) {}

  canActivate(): boolean | UrlTree {
    const token = localStorage.getItem('token');
    const isAdmin = localStorage.getItem('isAdmin') === '1';
    if (token && !isAdmin) return true;
    return this.router.createUrlTree(['/login'], { queryParams: { returnUrl: '/my-orders' } });
  }
}
