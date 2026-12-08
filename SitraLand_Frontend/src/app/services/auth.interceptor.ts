import { Injectable } from '@angular/core';
import {
  HttpErrorResponse,
  HttpEvent,
  HttpHandler,
  HttpInterceptor,
  HttpRequest
} from '@angular/common/http';
import { Router } from '@angular/router';
import { NotifierService } from 'angular-notifier';
import { Observable, throwError } from 'rxjs';
import { catchError } from 'rxjs/operators';
import { environment } from '../../environments/environment';

@Injectable()
export class AuthInterceptor implements HttpInterceptor {
  private handlingAuthError = false;

  constructor(
    private router: Router,
    private notifier: NotifierService
  ) { }

  intercept(req: HttpRequest<any>, next: HttpHandler): Observable<HttpEvent<any>> {
    const token = localStorage.getItem('token');
    const isApiRequest = req.url.startsWith(environment.url) || req.url.startsWith('/api/');

    if (token && isApiRequest && !req.headers.has('Authorization')) {
      req = req.clone({
        setHeaders: { Authorization: `Bearer ${token}` }
      });
    }

    return next.handle(req).pipe(
      catchError((error: HttpErrorResponse) => {
        if (isApiRequest && (error.status === 401 || error.status === 403)) {
          this.handleAuthError(error.status);
        }
        return throwError(() => error);
      })
    );
  }

  private handleAuthError(status: number) {
    const url = this.router.url || '';

    // An anonymous visitor can legitimately receive 401 from a protected API.
    // Do not redirect public storefront pages to login unless a session existed.
    if (status === 401 && !localStorage.getItem('token')) {
      return;
    }
    if (url.startsWith('/login') || url.startsWith('/signup')) {
      return;
    }

    // A 403 means the current identity is authenticated but lacks permission.
    // Keep the valid session so the user does not get logged out for forbidden actions.
    if (status === 403) {
      this.notifier.notify('error', 'دسترسی لازم برای این بخش را ندارید');
      return;
    }

    if (status !== 401 || this.handlingAuthError) {
      return;
    }

    this.clearSession();
    this.handlingAuthError = true;
    this.notifier.notify('warning', 'نشست شما منقضی شده است، دوباره وارد شوید');

    const returnUrl = url && url !== '/login' ? url : '/home';
    this.router.navigate(['/login'], { queryParams: { returnUrl } })
      .finally(() => { this.handlingAuthError = false; });
  }

  private clearSession() {
    localStorage.removeItem('token');
    localStorage.removeItem('userName');
    localStorage.removeItem('isAdmin');
  }
}
