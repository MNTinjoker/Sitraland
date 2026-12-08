import { ChangeDetectorRef, Component, OnDestroy, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { Meta, Title } from '@angular/platform-browser';
import { environment } from 'src/environments/environment';
import swal from "sweetalert2";
import { ActivatedRoute, Router } from '@angular/router';
import { Subscription } from 'rxjs';
import { LightboxService } from 'src/app/share/lightbox.service';
import { CartService } from 'src/app/services/cart.service';
import { UtilService } from 'src/app/services/util.service';
import { MainService } from 'src/app/services/main.service';
import { ResponsiveImageService } from 'src/app/services/responsive-image.service';


@Component({
  standalone: false,
  selector: 'app-product-detail',
  templateUrl: './product-detail.component.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrls: ['./product-detail.component.css']
})
export class ProductDetailComponent implements OnInit, OnDestroy {
  constructor(
    private changeDetectorRef: ChangeDetectorRef,
    private utilService: UtilService,
    private cartService: CartService,
    private router: Router,
    private activeRoute: ActivatedRoute,
    private _lightbox: LightboxService,
    private mainService: MainService,
    private pageTitle: Title,
    private meta: Meta,
    public responsiveImages: ResponsiveImageService
  ) { }

  server: string = environment.url + '/images/';
  productId: number = 0;
  productDetail: any = null;
  loader: boolean = true;
  notFound: boolean = false;
  propertyOption: any;
  propertyString: string = '';
  galleryImages: string[] = [];
  mainImage: string = '';
  txtPropertyList: any = [];
  textList: any = [];
  public album: any = [];
  selectedQuantity = 1;
  productThumbCarouselOption: any = { navText: ['<i class="fa fa-chevron-left"></i>', '<i class="fa fa-chevron-right"></i>'], items: 3, dots: false, nav: false };
  categoryId: any;
  private routeSub?: Subscription;
  private productLoadRequestId = 0;

  ngOnInit() {
    this.propertyOption = {
      multiple: false,
      tags: false,
    };

    this.routeSub = this.activeRoute.paramMap.subscribe(async params => {
      const id = +(params.get('id') || 0);
      if (!id) {
        this.productLoadRequestId++;
        this.productDetail = null;
        this.notFound = true;
        this.loader = false;
        this.updateSeo('محصول پیدا نشد | سیترالند', 'صفحه محصول موردنظر در فروشگاه سیترالند پیدا نشد.', `/product-detail/${id}`, true);
        this.changeDetectorRef.markForCheck();
        return;
      }

      this.productId = id;
      await this.loadProduct(id);
    });
  }

  ngOnDestroy(): void {
    this.productLoadRequestId++;
    this.routeSub?.unsubscribe();
  }

  async loadProduct(productId: number = this.productId) {
    const requestId = ++this.productLoadRequestId;
    this.productId = productId;
    this.loader = true;
    this.notFound = false;
    this.productDetail = null;
    this.updateSeo('در حال بارگذاری محصول | سیترالند', 'مشاهده مشخصات و خرید قطعات مینی‌بوس سیترا از فروشگاه سیترالند.', `/product-detail/${productId}`, true);
    this.selectedQuantity = 1;
    this.galleryImages = [];
    this.mainImage = '';
    this.changeDetectorRef.markForCheck();

    try {
      const data: any = await this.mainService.getProduct(productId).toPromise();
      if (requestId !== this.productLoadRequestId) {
        return;
      }

      this.productDetail = data?.['data'] ? data['data'][0] : null;
      this.categoryId = this.productDetail ? this.productDetail['categoryId'] : null;

      if (!this.productDetail) {
        this.notFound = true;
        this.updateSeo('محصول پیدا نشد | سیترالند', 'صفحه محصول موردنظر در فروشگاه سیترالند پیدا نشد.', `/product-detail/${productId}`, true);
        return;
      }

      const productName = String(this.productDetail.productName || 'محصول').trim();
      const description = this.stripHtml(this.productDetail.productDescription || this.productDetail.extraDetails || '')
        || `مشاهده مشخصات و خرید ${productName} از فروشگاه لوازم‌یدکی سیترالند.`;
      this.updateSeo(`${productName} | خرید قطعات سیترا از سیترالند`, description, `/product-detail/${productId}`, false);

      // The product response already contains the primary image path. Render and
      // preload it immediately; the optional gallery request must not block LCP.
      const primaryImage = String(this.productDetail.imageFolderPath || '').trim();
      this.galleryImages = primaryImage ? [primaryImage] : [];
      this.mainImage = primaryImage;
      if (primaryImage) {
        this.preloadProductImage(primaryImage);
      }
      this.changeDetectorRef.markForCheck();
      void this.getProductGallery(productId, requestId);
    } catch (error) {
      if (requestId !== this.productLoadRequestId) {
        return;
      }
      this.utilService.showNotify('خطا در دریافت اطلاعات محصول', 'error');
      this.notFound = true;
    } finally {
      if (requestId === this.productLoadRequestId) {
        this.loader = false;
        this.changeDetectorRef.markForCheck();
      }
    }
  }

  retry() {
    this.loadProduct();
  }

  private stripHtml(value: string): string {
    return String(value || '').replace(/<[^>]*>/g, ' ').replace(/&nbsp;/gi, ' ')
      .replace(/&amp;/gi, '&').replace(/&quot;/gi, '"').replace(/&#39;/gi, "'")
      .replace(/\s+/g, ' ').trim().slice(0, 155);
  }

  private updateSeo(title: string, description: string, path: string, noindex: boolean): void {
    const canonicalUrl = `https://www.sitraland.com${path}`;
    this.pageTitle.setTitle(title);
    this.meta.updateTag({ name: 'description', content: description });
    this.meta.updateTag({ property: 'og:title', content: title });
    this.meta.updateTag({ property: 'og:description', content: description });
    this.meta.updateTag({ property: 'og:type', content: 'product' });
    this.meta.updateTag({ property: 'og:url', content: canonicalUrl });
    this.meta.updateTag({ name: 'robots', content: noindex ? 'noindex,follow' : 'index,follow' });
    let canonical = document.querySelector('link[rel="canonical"]') as HTMLLinkElement | null;
    if (!canonical) {
      canonical = document.createElement('link');
      canonical.setAttribute('rel', 'canonical');
      document.head.appendChild(canonical);
    }
    canonical.href = canonicalUrl;
  }

  async getProductGallery(productId: number = this.productId, requestId: number = this.productLoadRequestId) {
    const primaryImage = String(this.productDetail?.imageFolderPath || '').trim();
    this.galleryImages = primaryImage ? [primaryImage] : [];

    try {
      const res = await this.mainService.getProductGallery(productId).toPromise();
      if (requestId !== this.productLoadRequestId) {
        return;
      }
      (res?.['data'] || []).forEach((path: string) => {
        if (path && this.galleryImages.indexOf(path) === -1) {
          this.galleryImages.push(path);
        }
      });
    } catch (error) {
      // The gallery is optional; the main product image is still shown.
    }

    if (requestId === this.productLoadRequestId) {
      const firstImage = this.galleryImages.length > 0 ? this.galleryImages[0] : primaryImage;
      if (firstImage) {
        this.preloadProductImage(firstImage);
        this.mainImage = firstImage;
      }
      this.changeDetectorRef.markForCheck();
    }
  }

  private preloadProductImage(imagePath: string): void {
    let preload = document.querySelector('link[data-product-lcp-preload]') as HTMLLinkElement | null;
    if (!preload) {
      preload = document.createElement('link');
      preload.rel = 'preload';
      preload.as = 'image';
      preload.setAttribute('fetchpriority', 'high');
      preload.setAttribute('data-product-lcp-preload', 'true');
      document.head.appendChild(preload);
    }
    preload.href = this.responsiveImages.url(imagePath, 960);
    preload.setAttribute('imagesrcset', this.responsiveImages.srcSet(imagePath, [480, 800, 1200, 1600]));
    preload.setAttribute('imagesizes', '(max-width: 992px) 100vw, 50vw');
  }

  changeQuantity(delta: number): void {
    const stock = Math.max(0, Number(this.productDetail?.count) || 0);
    this.selectedQuantity = Math.min(stock, Math.max(1, this.selectedQuantity + delta));
  }

  addToCart() {
    if (!this.productDetail || this.productDetail.count < 1) {
      return;
    }

    const availableStock = Math.max(0, Number(this.productDetail.count) || 0);
    const quantity = Math.min(availableStock, Math.max(1, Number(this.selectedQuantity) || 1));
    try {
      const added = this.cartService.addProduct(this.productId, quantity, availableStock);
      if (!added) {
        this.utilService.showNotify('موجودی کافی برای تعداد انتخاب‌شده در سبد خرید وجود ندارد.', 'warning');
        return;
      }

      this.utilService.showNotify(`${quantity} عدد از محصول به سبد خرید اضافه شد.`, 'success');

      if (this.productDetail.category != '13') {
        const swalWithBootstrapButtons: any = (swal as any).mixin({
          customClass: {
            confirmButton: "btn btn-success mx-1",
            cancelButton: "btn btn-warning",
          },
          buttonsStyling: false,
        });
        swalWithBootstrapButtons.fire({
          title: "با موفقیت ثبت شد",
          html: this.getPropertyText(),
          type: "success",
          showCancelButton: true,
          confirmButtonText: "ادامه خرید",
          cancelButtonText: "رفتن به سبد خرید",
          reverseButtons: false,
        }).then((result: any) => {
          if (result && !result.value) {
            this.router.navigate(['/basket']);
          }
        });
      }
    } catch (error) {
      this.utilService.showNotify('خطا در افزودن به سبد خرید', 'error');
    }
  }

  private escapeHtml(value: any): string {
    return String(value ?? '').replace(/[&<>"']/g, character => {
      const entities: { [key: string]: string } = {
        '&': '&amp;',
        '<': '&lt;',
        '>': '&gt;',
        '"': '&quot;',
        "'": '&#39;'
      };
      return entities[character];
    });
  }

  getPropertyText() {
    const productName = this.escapeHtml(this.productDetail?.productName ?? '');
    const quantity = Math.max(1, Number(this.selectedQuantity) || 1);
    const price = this.productDetail?.price == null
      ? 'استعلام قیمت'
      : this.escapeHtml((Number(this.productDetail.price) * quantity).toString().replace(/(\d)(?=(\d{3})+(?!\d))/g, '$1,'));
    const details = (this.txtPropertyList || []).map(item =>
      `<p style="font-size:12px"><span style="font-weight:bold">${this.escapeHtml(item?.title)} : ${this.escapeHtml(item?.value)}</span></p>`
    ).join('');

    return [
      '<div class="text-end">',
      '<p style="font-size:12px" class="sweetP">جزئیات سفارش به شرح زیر است</p>',
      `<p style="font-size:12px">کالا: <span style="font-weight:bold">${productName}</span></p>`,
      `<p style="font-size:12px">به تعداد: <span style="font-weight:bold">${quantity} عدد</span></p>`,
      `<p style="font-size:12px">قیمت کلی: <span style="font-weight:bold">${price}${this.productDetail?.price == null ? '' : ' ریال'}</span></p>`,
      details,
      '</div>'
    ].join('');
  }

  open(src): void {
    this.album = [];
    let startIndex = 0;

    this.galleryImages.forEach((image, index) => {
      if (image === src) {
        startIndex = index;
      }
      this.album.push({
        type: 'image',
        src: this.server + image
      });
    });

    if (this.album.length === 0) {
      return;
    }

    this._lightbox.open(this.album, startIndex, { showZoom: true, showImageNumberLabel: true, alwaysShowNavOnTouchDevices: true, centerVertically: false });
  }

  close(): void {
    this._lightbox.close();
  }

  changeimage(image: string) {
    this.mainImage = image;
  }
}