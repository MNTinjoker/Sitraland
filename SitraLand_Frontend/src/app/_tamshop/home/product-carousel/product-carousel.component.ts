import { Component, Input, OnChanges, SimpleChanges, ChangeDetectionStrategy, signal } from '@angular/core';
import { Router } from '@angular/router';
import { CartService } from 'src/app/services/cart.service';
import { MainService } from 'src/app/services/main.service';
import { UtilService } from 'src/app/services/util.service';
import { ResponsiveImageService } from 'src/app/services/responsive-image.service';
import { environment } from 'src/environments/environment';

@Component({
  standalone: false,
  selector: 'app-product-carousel',
  templateUrl: './product-carousel.component.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrls: ['./product-carousel.component.css']
})
export class ProductCarouselComponent implements OnChanges {

  constructor(
    private mainService: MainService,
    private router: Router,
    private utilService: UtilService,
    private cartService: CartService,
    public responsiveImages: ResponsiveImageService
  ) { }
  responsiveCarouselOptions: any[] = [
    { breakpoint: '1024px', numVisible: 3, numScroll: 3 },
    { breakpoint: '768px', numVisible: 2, numScroll: 2 },
    { breakpoint: '560px', numVisible: 2, numScroll: 2 }
  ];
  server: string = environment.url + '/images/';
  allItemList: any = [];
  hasProduct = signal(false);
  loading = true;
  loadError = false;
  allItemListEngine: any = [];
  hasProductEngine: boolean = false;
  allItemListGearbox: any = [];
  hasProductGearbox: boolean = false;
  statuseText: any;
  @Input() categoryId;
  private loadRequestId = 0;

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['categoryId'] && this.categoryId != null) {
      this.statuseText = this.categoryId;
      this.getCategoryProducts(this.categoryId);
    }
  }

  async getCategoryProducts(id) {
    const requestId = ++this.loadRequestId;
    this.loading = true;
    this.loadError = false;
    this.hasProduct.set(false);
    try {
      const data: any = await this.mainService.getCategory(id).toPromise();
      if (requestId !== this.loadRequestId) return;
      this.allItemList = Array.isArray(data?.data) ? data.data : [];
      this.hasProduct.set(this.allItemList.length > 0);
    } catch (error) {
      if (requestId !== this.loadRequestId) return;
      this.allItemList = [];
      this.hasProduct.set(false);
      this.loadError = true;
    } finally {
      if (requestId === this.loadRequestId) this.loading = false;
    }
  }

  goToProductDetail(id) {
    this.router.navigate(['/product-detail', id]);
  }

  addToCart(id, event?: Event) {
    if (event) event.stopPropagation();

    const product = this.allItemList.find((item: any) => Number(item.productId) === Number(id));
    const availableStock = Math.max(0, Number(product?.count) || 0);
    if (!product || availableStock < 1) {
      this.utilService.showNotify('این کالا در حال حاضر موجود نیست.', 'warning');
      return;
    }

    try {
      const added = this.cartService.addProduct(id, 1, availableStock);
      if (!added) {
        this.utilService.showNotify('تعداد این محصول در سبد خرید به سقف موجودی رسیده است.', 'warning');
        return;
      }
      this.utilService.showNotify('محصول به سبد خرید اضافه شد.', 'success');
    } catch (error) {
      this.utilService.showNotify('خطا در افزودن به سبد خرید', 'error');
    }
  }
}