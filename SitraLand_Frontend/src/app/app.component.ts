import { HttpClient } from '@angular/common/http';
import { AfterViewInit, Component, OnDestroy, OnInit, ChangeDetectionStrategy, NgZone } from '@angular/core';
import { NavigationCancel, NavigationEnd, NavigationError, NavigationStart, Router } from '@angular/router';

@Component({
  standalone: false,
  selector: 'app-root',
  templateUrl: './app.component.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrls: ['./app.component.css']
})
export class AppComponent implements OnInit, AfterViewInit, OnDestroy {
  title = 'SitraLand';
  readonly withOutMenu = ['/signup', '/login'];
  showFooter = true;
  footerLayoutReady = false;

  private viewInitialized = false;
  private footerLayoutObserver: ResizeObserver | null = null;
  private footerRevealTimer: ReturnType<typeof setTimeout> | null = null;
  private footerRevealFallbackTimer: ReturnType<typeof setTimeout> | null = null;

  constructor(
    private http: HttpClient,
    private router: Router,
    private zone: NgZone
  ) {
    this.syncFooterVisibility(location.pathname);
    this.router.events.subscribe(event => {
      const trace = ((window as any).__sitraRouteTrace ||= []);
      if (event instanceof NavigationStart) {
        this.deferFooterUntilRouteSettles();
        trace.push({ type: 'NavigationStart', url: event.url, at: Math.round(performance.now()) });
      } else if (event instanceof NavigationEnd) {
        trace.push({ type: 'NavigationEnd', url: event.urlAfterRedirects, at: Math.round(performance.now()) });
        this.syncFooterVisibility(event.urlAfterRedirects);
      } else if (event instanceof NavigationCancel) {
        trace.push({ type: 'NavigationCancel', url: event.url, reason: event.reason, at: Math.round(performance.now()) });
        this.syncFooterVisibility(this.router.url);
      } else if (event instanceof NavigationError) {
        trace.push({ type: 'NavigationError', url: event.url, error: String(event.error), at: Math.round(performance.now()) });
        this.syncFooterVisibility(this.router.url);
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

  ngAfterViewInit(): void {
    this.viewInitialized = true;
    const routeContent = document.querySelector('.route-content');
    if (typeof ResizeObserver !== 'undefined' && routeContent) {
      this.footerLayoutObserver = new ResizeObserver(() => this.scheduleFooterReveal());
      this.footerLayoutObserver.observe(routeContent);
    }
    this.scheduleFooterReveal(true);
  }

  ngOnDestroy(): void {
    this.footerLayoutObserver?.disconnect();
    this.clearFooterRevealTimers();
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
    this.showFooter = visible;
    if (visible) {
      this.scheduleFooterReveal(true);
    } else {
      this.clearFooterRevealTimers();
      this.footerLayoutReady = false;
    }

    document.documentElement.classList.toggle('sitra-auth-route', !visible);
    document.documentElement.dataset.sitraFooterVisible = String(visible);
    document.documentElement.dataset.sitraRouterUrl = url || location.pathname;
    const trace = ((window as any).__sitraFooterTrace ||= []);
    trace.push({ visible, url: url || location.pathname, at: Math.round(performance.now()) });
    if (trace.length > 40) trace.splice(0, trace.length - 40);
  }

  private deferFooterUntilRouteSettles(): void {
    this.clearFooterRevealTimers();
    if (this.showFooter) {
      this.zone.run(() => {
        this.footerLayoutReady = false;
      });
    }
  }

  private scheduleFooterReveal(startFallback = false): void {
    if (!this.viewInitialized || !this.showFooter) return;

    this.zone.run(() => {
      this.footerLayoutReady = false;
    });

    if (this.footerRevealTimer !== null) {
      clearTimeout(this.footerRevealTimer);
    }
    if (startFallback || this.footerRevealFallbackTimer === null) {
      if (this.footerRevealFallbackTimer !== null) {
        clearTimeout(this.footerRevealFallbackTimer);
      }
      this.footerRevealFallbackTimer = setTimeout(() => this.revealFooter(), 4000);
    }

    this.footerRevealTimer = setTimeout(() => this.revealFooter(), 600);
  }

  private revealFooter(): void {
    this.clearFooterRevealTimers();
    if (this.showFooter) {
      this.zone.run(() => {
        this.footerLayoutReady = true;
      });
    }
  }

  private clearFooterRevealTimers(): void {
    if (this.footerRevealTimer !== null) {
      clearTimeout(this.footerRevealTimer);
      this.footerRevealTimer = null;
    }
    if (this.footerRevealFallbackTimer !== null) {
      clearTimeout(this.footerRevealFallbackTimer);
      this.footerRevealFallbackTimer = null;
    }
  }

  shouldShowFooter(url: string): boolean {
    const path = String(url || '/').split(/[?#]/)[0].replace(/\/+$/, '') || '/';
    return !this.withOutMenu.includes(path);
  }
}
