import { Component, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { Router, ActivatedRoute } from '@angular/router';
import { environment } from 'src/environments/environment';
import { LightboxService } from 'src/app/share/lightbox.service';
import { UtilService } from 'src/app/services/util.service';
import { MainService } from 'src/app/services/main.service';

@Component({
  standalone: false,
  selector: 'app-order-detail',
  templateUrl: './order-detail.component.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrls: ['./order-detail.component.css']
})
export class OrderDetailComponent implements OnInit {

  constructor(
    private router: Router,
    private activeRoute: ActivatedRoute,
    private utilService: UtilService,
    private _lightbox: LightboxService,
    private mainService: MainService
  ) { }

  orderId: any;
  ordersDetail: any = [];
  ordersDetailList: any = [];
  server: string = environment.url + '/images/';
  totalPrice;
  notShow = true;
  productsIdList: any[] = [];
  loading = false;
  loadError = false;
  isCustomerView = false;

  get hasUnpricedItems(): boolean {
    return this.ordersDetailList.some((item: any) => !item.isLegacy && item.unitPrice == null);
  }

  async ngOnInit() {
    this.orderId = this.activeRoute.snapshot.paramMap.get('id');
    this.isCustomerView = this.router.url.startsWith('/my-orders/');
    await this.getOrderDetails();
  }

  /**
   * Maps both current BasketItems snapshots and legacy Basket arrays to the
   * view model. Legacy orders intentionally have no historical price/image.
   */
  mapOrderItems(order: any): any[] {
    if (Array.isArray(order?.items) && order.items.length > 0) {
      return order.items.map((item: any) => ({
        productName: item.productName || 'محصول',
        productId: item.productId,
        fldCountProduct: item.quantity,
        unitPrice: item.unitPrice ?? null,
        lineTotal: item.unitPrice != null && item.quantity != null
          ? item.unitPrice * item.quantity
          : null,
        imageFolderPath: item.imageFolderPath || null,
        isLegacy: false
      }));
    }

    const productIds = Array.isArray(order?.productId) ? order.productId : [];
    const counts = Array.isArray(order?.count) ? order.count : [];
    const titles = typeof order?.titles === 'string' ? order.titles.split(/[,،]/) : [];

    return productIds.map((productId: any, index: number) => {
      const rawCount = counts[index];
      const parsedCount = rawCount === null || rawCount === undefined || rawCount === ''
        ? 0
        : Number(rawCount);

      return {
        productName: (titles[index] || '').trim() || 'محصول',
        productId,
        fldCountProduct: Number.isFinite(parsedCount) ? parsedCount : 0,
        unitPrice: null,
        lineTotal: null,
        imageFolderPath: null,
        isLegacy: true
      };
    });
  }

  async getOrderDetails() {
    this.loading = true;
    this.loadError = false;
    try {
      this.ordersDetail = [];
      const response = this.isCustomerView
        ? await this.mainService.getCustomerBasket(this.orderId).toPromise()
        : await this.mainService.getBasket(this.orderId).toPromise();
      if (response && response['data']) {
        this.ordersDetail = response['data'];
        this.ordersDetailList = this.mapOrderItems(this.ordersDetail);
      } else {
        this.ordersDetailList = [];
      }

      this.totalPrice = this.ordersDetail?.totalPrice;
      if (!response || !response['data']) {
        this.loadError = true;
      }
    } catch (error: any) {
      this.loadError = true;
      this.utilService.showNotify(error?.error?.message || 'خطا در دریافت اطلاعات سفارش', 'error');
    } finally {
      this.loading = false;
    }
  }

  gotoOrderList() {
    this.router.navigate([this.isCustomerView ? '/my-orders' : '/admin/orders-report']);
  }

}
