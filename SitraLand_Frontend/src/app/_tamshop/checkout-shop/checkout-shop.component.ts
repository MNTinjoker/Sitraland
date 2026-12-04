import { ChangeDetectorRef, Component, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { Router, ActivatedRoute } from '@angular/router';
import moment from 'jalali-moment';
import { CartService } from 'src/app/services/cart.service';
import { MainService } from 'src/app/services/main.service';
import { UtilService } from 'src/app/services/util.service';
import { environment } from 'src/environments/environment';

@Component({
  standalone: false,
  selector: 'app-checkout-shop',
  templateUrl: './checkout-shop.component.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrls: ['./checkout-shop.component.css']
})
export class CheckoutShopComponent implements OnInit {

  constructor(
    private changeDetectorRef: ChangeDetectorRef,
    private router: Router,
    private activeRoute: ActivatedRoute,
    private utilService: UtilService,
    private cartService: CartService,
    private mainService: MainService,
  ) { }
  server: string = environment.url + '/images/';

  selectedAddressData: any = [];
  selectedAddressDataModel: any = {};
  selectedAddress: boolean;
  selectedAddressId: any;
  totalItems: any;
  orderTrackingId: any;
  cartDetail: any = [];
  submit = false;
  showConfirmAddress: boolean = false;
  finalPrice: number = 0;
  defaultFinalPrice: number = 0;
  hasUnpricedItems = false;
  orderDescription: string;
  receiverName: string;
  buttonTxt: string = 'ثبت سفارش';
  propertyItemsList: any = [];
  textList = []
  step: string = '1';
  finalText: string = 'ذخیره';
  userInfo: any = [];
  validationErrors: { [key: string]: string } = {};
  private currentOrderRequestId: string | null = null;
  private currentOrderFingerprint: string | null = null;

  async ngOnInit() {
    await this.getCartDetail();
    this.changeDetectorRef.markForCheck();
  }


  fillAddress() {
    this.selectedAddressDataModel = {};
    this.selectedAddressDataModel.fullAddress = this.selectedAddressData['cityName']
      + ',' + this.selectedAddressData['fldMainStreet']
      + ',' + this.selectedAddressData['fldSubStreet']
      + ',' + this.selectedAddressData['fldAlley']
      + ',' + this.selectedAddressData['fldPlate']
      + ',' + this.selectedAddressData['fldUnit'];
    this.selectedAddressDataModel.postalCode = this.selectedAddressData['fldPostalCode'];
    this.selectedAddressDataModel.plaqueNumber = this.selectedAddressData['fldPlate'];
    this.selectedAddressDataModel.unitNumber = this.selectedAddressData['fldUnit'];
    this.selectedAddressId = this.selectedAddressData['fldPkAddress'];
  }

  backToFirstStep() {
    this.step = '1';
  }

  finalOrder() {
    this.step = '3';
  }

  gotoSecondStep() {
    this.step = '2';
  }

  async getCartDetail() {
    const orders = this.cartService.getOrders();
    if (!orders.length) {
      this.router.navigate(['/basket']);
      return;
    }

    const ids = orders.map((o: any) => o.id);

    try {
      const data = await this.mainService.cart(ids).toPromise();
      const hasUnavailableItems = !Array.isArray(data)
        || data.length !== orders.length
        || data.some((entry: any, index: number) =>
          !entry?.[0] || Number(entry[0].productId) !== Number(orders[index].id));

      if (hasUnavailableItems) {
        throw new Error('cart_contains_unavailable_items');
      }

      const hasInsufficientStock = data.some((entry: any, index: number) =>
        Number(entry[0].count) < Number(orders[index].Number));

      if (hasInsufficientStock) {
        throw new Error('cart_stock_changed');
      }

      this.cartDetail = data.map((entry: any) => entry[0]);
      this.hasUnpricedItems = this.cartDetail.some((product: any) => product.price == null);

      const orderedIds: any[] = [];
      const numbers: any[] = [];
      const newCounts: any[] = [];
      const names: string[] = [];
      let total = 0;
      let items = 0;

      this.cartDetail.forEach((product: any) => {
        const order = orders.find((o: any) => o.id == product.productId);
        const count = Number(order?.Number) || 1;
        product.orderCount = count;
        orderedIds.push(product.productId);
        numbers.push(count);
        newCounts.push(this.normalizeLastCount(order?.newCount));
        names.push(product.productName);
        total += (Number(product.price) || 0) * count;
        items += count;
      });

      if (!this.cartDetail.length) {
        this.router.navigate(['/basket']);
        return;
      }

      this.userInfo.productId = orderedIds;
      this.userInfo.count = numbers;
      this.userInfo.lastCount = newCounts;
      this.userInfo.productNames = names.join(',');
      this.totalItems = items;
      this.finalPrice = total;
      this.defaultFinalPrice = total;
    } catch (error: any) {
      const message = error?.message === 'cart_contains_unavailable_items'
        ? 'برخی کالاهای سبد خرید دیگر در دسترس نیستند؛ لطفاً آن‌ها را در سبد خرید بررسی و حذف کنید.'
        : error?.message === 'cart_stock_changed'
          ? 'موجودی بعضی کالاها تغییر کرده است؛ لطفاً تعداد آن‌ها را در سبد خرید اصلاح کنید.'
          : 'خطا در دریافت اطلاعات سبد خرید';
      this.utilService.showNotify(message, 'error');
      this.router.navigate(['/basket']);
    }
  }


  isValidIranianNationalCode(code: string): boolean {
    if (!/^[0-9]{10}$/.test(code) || /^([0-9])\1{9}$/.test(code)) {
      return false;
    }

    const digits = code.split('').map(Number);
    const sum = digits.slice(0, 9)
      .reduce((total, digit, index) => total + digit * (10 - index), 0);
    const remainder = sum % 11;
    const expected = remainder < 2 ? remainder : 11 - remainder;
    return digits[9] === expected;
  }

  confirmAddressModal() {
    const mobile = String(this.userInfo.mobile || '').trim();
    const nationalCode = String(this.userInfo.nationalCode || '').trim();
    const errors: { [key: string]: string } = {};

    if (!String(this.userInfo.name || '').trim()) errors.name = 'نام را وارد کنید.';
    if (!String(this.userInfo.lastName || '').trim()) errors.lastName = 'نام خانوادگی را وارد کنید.';
    if (!mobile) errors.mobile = 'شماره همراه را وارد کنید.';
    else if (!/^09\d{9}$/.test(mobile)) errors.mobile = 'شماره همراه باید با ۰۹ شروع شود و ۱۱ رقم باشد.';
    if (nationalCode && !this.isValidIranianNationalCode(nationalCode)) errors.nationalCode = 'کد ملی معتبر نیست؛ لطفاً کد ملی ۱۰ رقمی صحیح وارد کنید.';
    if (!String(this.userInfo.State || '').trim()) errors.State = 'استان را وارد کنید.';
    if (!String(this.userInfo.address || '').trim()) errors.address = 'نشانی تحویل را وارد کنید.';

    this.validationErrors = errors;
    if (Object.keys(errors).length > 0) {
      this.utilService.showNotify(Object.values(errors)[0], 'error');
      return;
    }

    this.userInfo.name = String(this.userInfo.name).trim();
    this.userInfo.lastName = String(this.userInfo.lastName).trim();
    this.userInfo.State = String(this.userInfo.State).trim();
    this.userInfo.address = String(this.userInfo.address).trim();
    this.userInfo.mobile = mobile;
    this.userInfo.nationalCode = nationalCode;
    this.receiverName = this.userInfo.name + ' ' + this.userInfo.lastName;
    this.showConfirmAddress = true;
  }

  async confirmAddress() {
    this.utilService.showNotify("با موفقیت ثبت شد", "success");
    this.showConfirmAddress = false;
    this.step = '2';
  }


  async finalApproval() {
    if (this.submit) {
      return;
    }

    if (!Array.isArray(this.userInfo.productId) || this.userInfo.productId.length === 0) {
      this.utilService.showNotify('سبد خرید نامعتبر است، لطفا دوباره بررسی کنید', 'error');
      return;
    }

    const confirm = await this.utilService.sweetAlert({
      title: "از تکمیل سفارشت مطمئنی؟",
      message: '',
    });
    if (!confirm || !confirm.value) {
      return;
    }

    this.submit = true;
    this.buttonTxt = 'در حال ثبت...';
    this.changeDetectorRef.markForCheck();

    const model = {
      name: this.userInfo.name,
      lastName: this.userInfo.lastName,
      address: this.userInfo.address,
      nationalCode: String(this.userInfo.nationalCode || '').trim() || null,
      count: this.userInfo.count.map((value: any) => Number(value)),
      productId: this.userInfo.productId.map((value: any) => Number(value)),
      mobile: this.userInfo.mobile,
      status: 0,
      basketCode: null,
      tozihat: String(this.userInfo.orderDescription || '').trim() || null,
      ostan: this.userInfo.State,
      titles: this.userInfo.productNames,
      lastCount: (this.userInfo.lastCount || []).map((value: any) => this.normalizeLastCount(value)),
      basketDate: moment().format('jYYYY/jMM/jDD'),
      totalPrice: this.finalPrice
    };

    try {
      const requestId = await this.getOrderRequestId(model);
      const orderModel = { ...model, requestId };
      const res: any = await this.mainService.saveOrder(orderModel).toPromise();
      if (!res || res['code'] != 200) {
        this.utilService.showNotify(res?.['message'] || 'خطا در ثبت سفارش', 'error');
        return;
      }

      this.orderTrackingId = res['message'];
      sessionStorage.removeItem('sitraland.checkout.request');
      this.currentOrderRequestId = null;
      this.currentOrderFingerprint = null;
      this.cartService.clear();
      localStorage.removeItem("productFinalList");
      this.step = '3';
    } catch (error: any) {
      this.utilService.showNotify(this.getOrderErrorMessage(error), 'error');
    } finally {
      this.submit = false;
      this.buttonTxt = 'ثبت سفارش';
      this.changeDetectorRef.markForCheck();
    }
  }


  private normalizeLastCount(value: any): number {
    const count = Number(value);
    return Number.isSafeInteger(count) && count >= 0 ? count : 0;
  }

  private getOrderErrorMessage(error: any): string {
    const payload = error?.error;
    const fieldLabels: { [key: string]: string } = {
      Name: 'نام', LastName: 'نام خانوادگی', Address: 'نشانی', NationalCode: 'کد ملی',
      RequestId: 'شناسه درخواست', Count: 'تعداد کالا', ProductId: 'شناسه کالا',
      Mobile: 'شماره همراه', Ostan: 'استان', Tozihat: 'توضیحات سفارش', LastCount: 'موجودی کالا'
    };
    if (payload?.errors && typeof payload.errors === 'object') {
      const details = Object.entries(payload.errors)
        .flatMap(([field, messages]: [string, any]) => {
          const label = fieldLabels[field] || field;
          const values = Array.isArray(messages) ? messages : [messages];
          return values.filter(Boolean).map(message => label + ': ' + message);
        });
      if (details.length) return 'اطلاعات سفارش نیاز به اصلاح دارد: ' + details.join('؛ ');
    }
    return payload?.message || payload?.title || error?.message || 'خطا در ثبت سفارش، دوباره تلاش کنید';
  }

  private async getOrderRequestId(model: any): Promise<string> {
    const fingerprintPayload = {
      name: model.name,
      lastName: model.lastName,
      address: model.address,
      nationalCode: model.nationalCode,
      count: model.count,
      productId: model.productId,
      mobile: model.mobile,
      tozihat: model.tozihat,
      ostan: model.ostan
    };
    const encoded = new TextEncoder().encode(JSON.stringify(fingerprintPayload));
    const digest = await crypto.subtle.digest('SHA-256', encoded);
    const fingerprint = Array.from(new Uint8Array(digest))
      .map(value => value.toString(16).padStart(2, '0')).join('');
    const storageKey = 'sitraland.checkout.request';

    if (this.currentOrderFingerprint === fingerprint && this.currentOrderRequestId) {
      return this.currentOrderRequestId;
    }

    try {
      const saved = JSON.parse(sessionStorage.getItem(storageKey) || 'null');
      if (saved?.fingerprint === fingerprint && typeof saved.requestId === 'string') {
        return saved.requestId;
      }
    } catch {
      // A malformed session entry is replaced with a fresh request ID.
    }

    const requestId = typeof crypto.randomUUID === 'function'
      ? crypto.randomUUID()
      : 'xxxxxxxx-xxxx-4xxx-yxxx-xxxxxxxxxxxx'.replace(/[xy]/g, character => {
        const random = crypto.getRandomValues(new Uint8Array(1))[0] & 15;
        return (character === 'x' ? random : (random & 3) | 8).toString(16);
      });
    this.currentOrderRequestId = requestId;
    this.currentOrderFingerprint = fingerprint;
    try {
      sessionStorage.setItem(storageKey, JSON.stringify({ fingerprint, requestId }));
    } catch {
      // The in-memory request still protects repeated clicks during this page session.
    }
    return requestId;
  }

  gotoBasket() {
    this.router.navigate(['/basket']);
  }

  gotoTamShop() {
    this.router.navigate(['/home']);
  }

  cancelConfirmAddress() {
    this.showConfirmAddress = false;
  }

}
