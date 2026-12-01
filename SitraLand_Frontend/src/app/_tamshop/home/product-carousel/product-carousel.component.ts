import { Component, Input, OnInit, ChangeDetectionStrategy, signal } from '@angular/core';
import { Router } from '@angular/router';
import { CartService } from 'src/app/services/cart.service';
import { MainService } from 'src/app/services/main.service';
import { UtilService } from 'src/app/services/util.service';
import { environment } from 'src/environments/environment';

@Component({
  standalone: false,
  selector: 'app-product-carousel',
  templateUrl: './product-carousel.component.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrls: ['./product-carousel.component.css']
})
export class ProductCarouselComponent implements OnInit {

  constructor(
    private mainService: MainService,
    private router: Router,
    private utilService: UtilService,
    private cartService: CartService
  ) { }
  responsiveCarouselOptions: any[] = [
    {
      breakpoint: '1024px',
      numVisible: 3,
      numScroll: 3
    },
    {
      breakpoint: '768px',
      numVisible: 2,
      numScroll: 2
    },
    {
      breakpoint: '560px',
      numVisible: 1,
      numScroll: 1
    }
  ];
  server: string = environment.url + '/images/';


  allItemList: any = [];
  hasProduct = signal(false);
  loading = false;
  loadError = false;

  allItemListEngine: any = [];
  hasProductEngine: boolean = false;

  allItemListGearbox: any = [];
  hasProductGearbox: boolean = false;
  statuseText: any;

  @Input() categoryId;

  async ngOnInit() {
    // The view has to be refreshed after the products are loaded.
    await this.getCategoryProducts(this.categoryId);
    this.statuseText = this.categoryId;
  }
  async getCategoryProducts(id) {
    this.loading = true;
    this.loadError = false;
    try {
      const data: any = await this.mainService.getCategory(id).toPromise();
      this.allItemList = Array.isArray(data?.data) ? data.data : [];
      this.hasProduct.set(this.allItemList.length > 0);
    } catch (error) {
      this.allItemList = [];
      this.hasProduct.set(false);
      this.loadError = true;
    } finally {
      this.loading = false;
    }
  }
  // async getCategoryEngine() {
  //   try {
  //     let data = await this.mainService.getCategory(2).toPromise();
  //     this.allItemListEngine = [];
  //     this.allItemListEngine = data["data"];
  //     if (this.allItemListEngine['length'] > 0) {
  //       this.hasProductEngine = true;
  //     }
  //   } catch (error) {
  //   }
  // }

  // async getCategorygearbox() {
  //   try {
  //     let data = await this.mainService.getCategory(3).toPromise();
  //     this.allItemListGearbox = [];
  //     this.allItemListGearbox = data["data"];
  //     if (this.allItemListGearbox['length'] > 0) {
  //       this.hasProductGearbox = true;
  //     }
  //   } catch (error) {
  //   }
  // }

  goToProductDetail(id) {
    this.router.navigate(['/product-detail', id]);
  }

  addToCart(id, event?: Event) {
    // The button is inside the card, the card must not open the product.
    if (event) {
      event.stopPropagation();
    }

    try {
      this.cartService.addProduct(id, 1);
      this.utilService.showNotify(`محصول به سبد خریدت اضافه شد `, 'success');
    } catch (error) {
      this.utilService.showNotify('خطا در افزودن به سبد خرید', 'error');
    }
  }

}
