import { HttpErrorResponse, HttpHandler, HttpRequest } from '@angular/common/http';
import { throwError } from 'rxjs';
import { vi } from 'vitest';
import { AuthInterceptor } from './auth.interceptor';

describe('AuthInterceptor', () => {
  beforeEach(() => localStorage.clear());

  async function triggerAuthError(status: number) {
    const router = {
      url: '/admin/orders-report',
      navigate: vi.fn().mockResolvedValue(true)
    } as any;
    const notifier = { notify: vi.fn() } as any;
    const handler = {
      handle: vi.fn(() => throwError(() => new HttpErrorResponse({ status })))
    } as unknown as HttpHandler;
    const interceptor = new AuthInterceptor(router, notifier);
    const request = new HttpRequest('GET', '/api/Basket/getAllBasket');

    await new Promise<void>(resolve => {
      interceptor.intercept(request, handler).subscribe({ error: () => resolve() });
    });

    return { router, notifier };
  }

  it('keeps the authenticated session after a 403 forbidden response', async () => {
    localStorage.setItem('token', 'valid-session-token');
    localStorage.setItem('isAdmin', '1');
    localStorage.setItem('userName', 'Admin');

    const { router, notifier } = await triggerAuthError(403);

    expect(localStorage.getItem('token')).toBe('valid-session-token');
    expect(localStorage.getItem('isAdmin')).toBe('1');
    expect(localStorage.getItem('userName')).toBe('Admin');
    expect(router.navigate).not.toHaveBeenCalled();
    expect(notifier.notify).toHaveBeenCalledWith('error', 'دسترسی لازم برای این بخش را ندارید');
  });

  it('does not redirect anonymous visitors after a 401 response', async () => {
    const { router, notifier } = await triggerAuthError(401);

    expect(localStorage.getItem('token')).toBeNull();
    expect(router.navigate).not.toHaveBeenCalled();
    expect(notifier.notify).not.toHaveBeenCalled();
  });

  it('clears the session and redirects after a 401 unauthorized response', async () => {
    localStorage.setItem('token', 'expired-session-token');
    localStorage.setItem('isAdmin', '1');
    localStorage.setItem('userName', 'Admin');

    const { router, notifier } = await triggerAuthError(401);

    expect(localStorage.getItem('token')).toBeNull();
    expect(localStorage.getItem('isAdmin')).toBeNull();
    expect(localStorage.getItem('userName')).toBeNull();
    expect(router.navigate).toHaveBeenCalledWith(['/login'], {
      queryParams: { returnUrl: '/admin/orders-report' }
    });
    expect(notifier.notify).toHaveBeenCalledWith('warning', 'نشست شما منقضی شده است، دوباره وارد شوید');
  });
});
