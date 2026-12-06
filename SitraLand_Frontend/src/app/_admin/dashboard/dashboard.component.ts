import { ChangeDetectionStrategy, ChangeDetectorRef, Component, OnInit } from '@angular/core';
import { Router } from '@angular/router';
import { MainService } from 'src/app/services/main.service';

@Component({
  standalone: false,
  selector: 'app-admin-dashboard',
  templateUrl: './dashboard.component.html',
  styleUrls: ['./dashboard.component.css'],
  changeDetection: ChangeDetectionStrategy.Eager
})
export class AdminDashboardComponent implements OnInit {
  loading = true;
  loadError = false;
  lastUpdated: Date | null = null;
  metrics: { products: number | null; categories: number | null; orders: number | null; pendingOrders: number | null; users: number | null; admins: number | null } = {
    products: null, categories: null, orders: null, pendingOrders: null, users: null, admins: null
  };

  constructor(
    private mainService: MainService,
    private router: Router,
    private cdr: ChangeDetectorRef
  ) { }

  ngOnInit(): void { this.loadMetrics(); }

  private countFrom(response: any): number | null {
    if (!response) return null;
    if (typeof response.totalCount === 'number') return response.totalCount;
    if (Array.isArray(response.data)) return response.data.length;
    if (typeof response.count === 'number') return response.count;
    return null;
  }

  async loadMetrics(): Promise<void> {
    this.loading = true;
    this.loadError = false;
    this.cdr.markForCheck();
    const requests = await Promise.all([
      this.mainService.getProducts(1, 1).toPromise().catch(() => null),
      this.mainService.getCategories().toPromise().catch(() => null),
      this.mainService.getAllBasket(1, 1, -1).toPromise().catch(() => null),
      this.mainService.getAllBasket(1, 1, 0).toPromise().catch(() => null),
      this.mainService.GetRoleBasedUsers('user').toPromise().catch(() => null),
      this.mainService.GetRoleBasedUsers('admin').toPromise().catch(() => null)
    ]);
    this.loadError = requests.some(response => this.countFrom(response) === null);
    this.metrics = {
      products: this.countFrom(requests[0]),
      categories: this.countFrom(requests[1]),
      orders: this.countFrom(requests[2]),
      pendingOrders: this.countFrom(requests[3]),
      users: this.countFrom(requests[4]),
      admins: this.countFrom(requests[5])
    };
    this.lastUpdated = new Date();
    this.loading = false;
    this.cdr.markForCheck();
  }

  navigate(path: string): void { this.router.navigateByUrl(path); }

  unavailable(value: number | null): string {
    return value === null ? '—' : value.toLocaleString('fa-IR');
  }
}
