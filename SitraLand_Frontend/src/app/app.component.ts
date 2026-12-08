import { HttpClient } from '@angular/common/http';
import { Component, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { NavigationCancel, NavigationEnd, NavigationError, NavigationStart, Router } from '@angular/router';

@Component({
  standalone: false,
  selector: 'app-root',
  templateUrl: './app.component.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrls: ['./app.component.css']
})
export class AppComponent implements OnInit {
  title = 'SitraLand';
  readonly withOutMenu = ['/signup', '/login'];
  showFooter = true;

  constructor(
    private http: HttpClient,
    private router: Router
  ) {
    this.syncFooterVisibility(location.pathname);
    this.router.events.subscribe(event => {
      const trace = ((window as any).__sitraRouteTrace ||= []);
      if (event instanceof NavigationStart) {
        trace.push({ type: 'NavigationStart', url: event.url, at: Math.round(performance.now()) });
      } else if (event instanceof NavigationEnd) {
        trace.push({ type: 'NavigationEnd', url: event.urlAfterRedirects, at: Math.round(performance.now()) });
        this.syncFooterVisibility(event.urlAfterRedirects);
      } else if (event instanceof NavigationCancel) {
        trace.push({ type: 'NavigationCancel', url: event.url, reason: event.reason, at: Math.round(performance.now()) });
      } else if (event instanceof NavigationError) {
        trace.push({ type: 'NavigationError', url: event.url, error: String(event.error), at: Math.round(performance.now()) });
      }
      if (trace.length > 40) trace.splice(0, trace.length - 40);
    });
  }

  ngOnInit() {
    // The UI redesign (v2) is the only design now. Its CSS lives in
    // assets/sl-redesign.js and the "sl-v2" class is set in index.html.
    // Only the keys of the old preview builds are cleaned up here.
    localStorage.removeItem('sl-v2');
    localStorage.removeItem('sitra-redesign-preview');
    document.body.classList.add('sl-v2');
    document.body.classList.remove('sitra-redesign-preview');
    document.documentElement.classList.remove('sitra-redesign-preview');
  }

  getIp() {
    this.http.get('https://api.ipify.org/?format=json').subscribe(
      (res: any) => {
        localStorage.setItem('ip', res.ip);
      },
      () => { }
    );
  }

  private syncFooterVisibility(url: string): void {
    const visible = this.shouldShowFooter(url);
    if (this.showFooter !== visible) {
      this.showFooter = visible;
    }
    document.documentElement.classList.toggle('sitra-auth-route', !visible);
    document.documentElement.dataset.sitraFooterVisible = String(visible);
    document.documentElement.dataset.sitraRouterUrl = url || location.pathname;
    const trace = ((window as any).__sitraFooterTrace ||= []);
    trace.push({ visible, url: url || location.pathname, at: Math.round(performance.now()) });
    if (trace.length > 40) trace.splice(0, trace.length - 40);
  }

  shouldShowFooter(url: string): boolean {
    const path = String(url || '/').split(/[?#]/)[0].replace(/\/+$/, '') || '/';
    return !this.withOutMenu.includes(path);
  }
}
