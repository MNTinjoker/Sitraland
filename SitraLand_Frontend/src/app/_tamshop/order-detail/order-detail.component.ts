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

  async ngOnInit() {
    this.orderId = this.activeRoute.snapshot.paramMap.get('id');
    await this.getOrderDetails();
  }

  async getOrderDetails() {
    this.loading = true;
    this.loadError = false;
    try {
      this.ordersDetail = [];
      const response = await this.mainService.getBasket(this.orderId).toPromise();
      if (response && response['data']) {
        this.ordersDetail = response['data'];
        this.ordersDetailList = Array.isArray(this.ordersDetail.items)
          ? this.ordersDetail.items.map((item: any) => ({
              productName: item.productName,
              productId: item.productId,
              fldCountProduct: item.quantity,
              unitPrice: item.unitPrice,
              lineTotal: item.unitPrice != null ? item.unitPrice * item.quantity : null,
              imageFolderPath: item.imageFolderPath
            }))
          : [];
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
    this.router.navigate(['/admin/orders-report']);
  }

}
