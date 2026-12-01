import { ChangeDetectorRef, Component, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { environment } from 'src/environments/environment';
import { CartService } from '../services/cart.service';
import { UtilService } from '../services/util.service';
import { Router } from '@angular/router';
import { MainService } from 'src/app/services/main.service';

@Component({
  standalone: false,
  selector: 'app-basket',
  templateUrl: './basket.component.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrls: ['./basket.component.css']
})
export class BasketComponent implements OnInit {

  constructor(
    private changeDetectorRef: ChangeDetectorRef,
    private utilService: UtilService,
    private cartService: CartService,
    private router: Router,
    private mainService: MainService
  ) { }

  mode: number;
  loader: boolean = false;
  loadError: boolean = false;
  cartDetail: any = [];
  server: string = environment.url + '/images/';
  totalPrice: number = 0;
  totalProduct: number = 0;
  finalPrice: number = 0;
  finalPriceLetters: string;
  productsId: any = [];

  ngOnInit(): void {
    this.mode = this.cartService.getCount() > 0 ? 1 : 2;
    this.getCartDetail();
  }

  async getCartDetail() {
    this.loader = true;
    this.loadError = false;
    this.changeDetectorRef.markForCheck();
    const orders = this.cartService.getOrders();

    if (!orders.length) {
      // A visitor without a basket gets the empty basket, not an error.
      this.mode = 2;
      this.cartDetail = [];
      this.calculatePrice();
      this.loader = false;
      this.changeDetectorRef.markForCheck();
      return;
    }

    this.getProductsId(orders);

    try {
      let data = await this.mainService.cart(this.productsId).toPromise();
      this.cartDetail = [];
      if (Array.isArray(data)) {
        data.forEach((element: any) => {
          if (element && element[0]) {
            this.cartDetail.push(element[0]);
          }
        });
      }

      for (let i = 0; i < this.cartDetail.length; i++) {
        let index = orders.findIndex((x: any) => x.id == this.cartDetail[i]["productId"]);
        if (index === -1) {
          continue;
        }
        this.cartDetail[i]["fldPurchaseLimit"] = this.cartDetail[i]["count"];
        this.cartDetail[i]["count"] = orders[index]['Number'];
      }

      if (this.cartDetail.length === 0) {
        this.mode = 2;
      } else {
        this.mode = 1;
      }

      this.calculatePrice();
    } catch (error) {
      this.loadError = true;
      this.utilService.showNotify('خطا در دریافت اطلاعات سبد خرید', 'error');
    } finally {
      this.loader = false;
      this.changeDetectorRef.markForCheck();
    }
  }

  removeBasket(id) {
    const orders = this.cartService.getOrders();
    const localIndex = orders.findIndex((x: any) => x.id == id);
    if (localIndex !== -1) {
      orders.splice(localIndex, 1);
    }

    this.getProductsId(orders);
    const productIndex = this.cartDetail.findIndex((x: any) => x.productId == id);
    if (productIndex !== -1) {
      this.cartDetail.splice(productIndex, 1);
    }

    this.cartService.setOrders(orders);

    if (orders.length === 0 || this.cartDetail.length === 0) {
      this.cartDetail = [];
      this.mode = 2;
    }

    this.calculatePrice();
  }

  eventProduct(id, event) {
    const index = this.cartDetail.findIndex((x: any) => x.productId == id);
    if (index === -1) {
      return;
    }

    const product = this.cartDetail[index];
    const limit = Number(product.fldPurchaseLimit) || Number(product.count) || 1;
    const current = Number(product.count) || 1;

    if (event == 1 && current >= limit) {
      return;
    }
    if (event != 1 && current <= 1) {
      return;
    }

    const orders = this.cartService.getOrders();
    const orderIndex = orders.findIndex((x: any) => x.id == id);
    if (orderIndex === -1) {
      return;
    }

    const delta = event == 1 ? 1 : -1;
    product.count = current + delta;
    orders[orderIndex]['Number'] = (Number(orders[orderIndex]['Number']) || current) + delta;
    if (orders[orderIndex]['newCount'] != null) {
      orders[orderIndex]['newCount'] = (Number(orders[orderIndex]['newCount']) || 0) - delta;
    }

    this.cartService.setOrders(orders);
    this.calculatePrice();
  }

  removeAllProduct() {
    if (!this.cartDetail.length) {
      return;
    }

    this.utilService.sweetAlert({
      title: 'سبد خرید خالی شود؟',
      message: 'تمام محصولات از سبد خرید حذف خواهند شد.'
    }).then(result => {
      if (!result.value) {
        return;
      }

      this.cartService.clear();
      this.cartDetail = [];
      this.totalPrice = 0;
      this.totalProduct = 0;
      this.mode = 2;
      this.changeDetectorRef.markForCheck();
    });
  }

  async finalSaveOrder(model) {
    sessionStorage.setItem('finalprice', this.finalPrice.toString())
    this.router.navigate(['/checkout-shop']);

  }

  getProductsId(orders) {
    const items = [];
    orders.forEach(async (element) => {
      items.push(element.id);
    });
    this.productsId = items;
  }

  getWithoutVat(price) {
    let courseAmount = 0;
    courseAmount = price / 1.10;
    let amount = Math.round(+courseAmount / 10000) * 10000 || 0;
    return amount;
  }

  async saveOrder() {
    this.utilService.sweetAlert({ title: "آیا از ثبت سفارش  مطمئن هستید ؟", message: '' }).then(async result => {
      if (result.value) {
        let productsJson = [];
        this.cartDetail.forEach(element => {
          let temp = {
            id: element.productId,
            count: element.count,
          }
          productsJson.push(temp);
        });

        let product = {
          products: productsJson,
          totalProduct: this.totalProduct
        }
        localStorage.setItem('productFinalList', JSON.stringify({ Product: product }));
        let model = {
          discount: 0,
          products: productsJson
        }
        await this.finalSaveOrder(model);
        this.changeDetectorRef.markForCheck();
      }
    })
  }

  calculatePrice() {
    this.totalPrice = 0;
    this.finalPrice = 0;
    this.cartDetail.forEach(element => {
      this.totalPrice = this.totalPrice + (element.price * element.count);
      this.finalPrice = this.finalPrice + (element.price * element.count);
    });
    this.totalProduct = 0;
    this.cartDetail.forEach(element => {
      this.totalProduct = this.totalProduct + (element.count);
    });
  }
}
