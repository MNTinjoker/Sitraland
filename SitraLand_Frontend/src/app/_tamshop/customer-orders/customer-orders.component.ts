import { ChangeDetectorRef, Component, OnDestroy, OnInit } from '@angular/core';
import { Router } from '@angular/router';
import { MainService } from 'src/app/services/main.service';

@Component({
  standalone: false,
  selector: 'app-customer-orders',
  templateUrl: './customer-orders.component.html',
  styleUrls: ['./customer-orders.component.css']
})
export class CustomerOrdersComponent implements OnInit, OnDestroy {
  orders: any[] = [];
  loading = true;
  loadError = false;
  page = 1;
  pageSize = 10;
  totalCount = 0;
  selectedStatus = -1;
  private loadRequestId = 0;

  constructor(private mainService: MainService, private router: Router, private cdr: ChangeDetectorRef) {}

  ngOnInit(): void { this.loadOrders(); }

  ngOnDestroy(): void { this.loadRequestId++; }

  async loadOrders(): Promise<void> {
    const requestId = ++this.loadRequestId;
    this.loading = true;
    this.loadError = false;
    this.cdr.markForCheck();
    try {
      const response: any = await this.mainService.getCustomerOrders(this.page, this.pageSize, this.selectedStatus).toPromise();
      if (requestId !== this.loadRequestId) return;
      this.orders = Array.isArray(response?.data) ? response.data : [];
      this.totalCount = Number(response?.totalCount || 0);
    } catch {
      if (requestId !== this.loadRequestId) return;
      this.orders = [];
      this.totalCount = 0;
      this.loadError = true;
    } finally {
      if (requestId === this.loadRequestId) {
        this.loading = false;
        this.cdr.markForCheck();
      }
    }
  }

  filter(status: number): void {
    this.selectedStatus = status;
    this.page = 1;
    this.loadOrders();
  }

  previous(): void { if (this.page > 1) { this.page--; this.loadOrders(); } }
  next(): void { if (this.page * this.pageSize < this.totalCount) { this.page++; this.loadOrders(); } }
  details(order: any): void { this.router.navigate(['/my-orders', order.basketCode]); }

  get totalPages(): number { return Math.max(1, Math.ceil(this.totalCount / this.pageSize)); }

  get statusLabel(): string {
    return this.selectedStatus === 0 ? 'در انتظار ارسال' : this.selectedStatus === 1 ? 'ارسال شده' : this.selectedStatus === 2 ? 'لغو شده' : 'همه سفارش‌ها';
  }
}
