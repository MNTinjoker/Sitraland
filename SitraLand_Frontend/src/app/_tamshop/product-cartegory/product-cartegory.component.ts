import { ChangeDetectorRef, Component, OnDestroy, OnInit, ChangeDetectionStrategy, signal } from '@angular/core';
import { Meta, Title } from '@angular/platform-browser';
import { ActivatedRoute, Router } from '@angular/router';
import { Subject, Subscription } from 'rxjs';
import { debounceTime, distinctUntilChanged } from 'rxjs/operators';
import { environment } from 'src/environments/environment';
import { SelectItem } from 'primeng/api';
import { CartService } from 'src/app/services/cart.service';
import { UtilService } from 'src/app/services/util.service';
import { MainService } from 'src/app/services/main.service';
import { ResponsiveImageService } from 'src/app/services/responsive-image.service';

@Component({
  standalone: false,
  selector: 'app-product-cartegory',
  templateUrl: './product-cartegory.component.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrls: ['./product-cartegory.component.css']
})
export class ProductCartegoryComponent implements OnInit, OnDestroy {

  constructor(
    private changeDetectorRef: ChangeDetectorRef,
    private mainService: MainService,
    private router: Router,
    private utilService: UtilService,
    private cartService: CartService,
    private activeRoute: ActivatedRoute,
    private pageTitle: Title,
    private meta: Meta,
    public responsiveImages: ResponsiveImageService
  ) { }
  cartegoryId: number = 2;
  title = signal("");
  productList: any = [];
  readonly catalogSkeletons = Array.from({ length: 16 }, (_, index) => index);
  layoutGird = "grid";
  categoryHomeList: any = [];
  sortOrder: number = -1;
  sortField: string = 'count';
  sortBar: boolean = false;
  server: string = environment.url + '/images/';
  productCategoryList: any = [];
  sortOptions!: SelectItem[];
  sortKey: string = '';
  isCustomStyle = false;
  totalRecords: number = 0;
  searchTerm: string = '';
  firstRecord: number = 0;
  loadingProducts = false;
  productsError = false;
  categoriesError = false;
  categoriesLoading = false;
  private lastLazyEvent: any = { first: 0, rows: 16 };
  private search$ = new Subject<string>();
  // Ignores late responses, so an older search can not overwrite a newer result.
  private loadRequestId = 0;
  private routeParamSub?: Subscription;

  async ngOnInit(): Promise<void> {
    this.sortOptions = [
      { label: 'موجودی بیشتر', value: 'count:desc' },
      { label: 'نام، الف تا ی', value: 'productName:asc' },
      { label: 'نام، ی تا الف', value: 'productName:desc' },
      { label: 'ارزان‌ترین', value: 'price:asc' },
      { label: 'گران‌ترین', value: 'price:desc' },
    ];
    this.sortKey = 'count:desc';
    let urlId = +this.activeRoute.snapshot.paramMap.get('id') || -1;
    this.cartegoryId = urlId;
    this.isCustomStyle = false;
    this.routeParamSub = this.activeRoute.paramMap.subscribe(params => {
      const routeId = Number(params.get('id') || -1);
      if (routeId === this.cartegoryId) return;
      this.cartegoryId = Number.isFinite(routeId) ? routeId : -1;
      this.firstRecord = 0;
      this.lastLazyEvent = { first: 0, rows: this.lastLazyEvent.rows || 16 };
      if (!this.categoriesLoading && this.categoryHomeList.length) {
        this.applySelectedCategory(this.cartegoryId);
        this.loadProducts(this.lastLazyEvent);
      }
    });
    this.searchTerm = this.activeRoute.snapshot.queryParamMap.get('search') ?? '';

    // The search waits a short moment, so typing on a slow phone does not send a
    // request for every letter. Every new search starts from the first page.
    this.search$
      .pipe(debounceTime(400), distinctUntilChanged())
      .subscribe(term => {
        this.searchTerm = term;
        this.firstRecord = 0;
        this.lastLazyEvent = { ...this.lastLazyEvent, first: 0, rows: this.lastLazyEvent.rows || 16 };
        this.loadProducts(this.lastLazyEvent);
      });

    await this.getCategoriess();
  }

  ngOnDestroy(): void {
    this.routeParamSub?.unsubscribe();
    this.search$.complete();
    this.loadRequestId++;
  }

  async getCategoriess() {
    this.categoriesLoading = true;
    this.categoriesError = false;
    this.changeDetectorRef.markForCheck();
    try {
    let data = await this.mainService.getCategories().toPromise();
    const categories = Array.isArray(data?.['data']) ? data['data'] : [];
    const seenCategoryIds = new Set<number>();
    const seenCategoryTitles = new Set<string>();
    const visibleCategories = categories.filter((category: any) => {
      const id = Number(category?.categoryId);
      const title = String(category?.categoryTitle ?? '')
        .trim()
        .replace(/[\s\u200c]+/g, '')
        .replace(/ي/g, 'ی')
        .replace(/ك/g, 'ک');
      if (!Number.isFinite(id) || id === -1 || !title || title === 'همهکالاها' ||
          seenCategoryIds.has(id) || seenCategoryTitles.has(title)) {
        return false;
      }
      seenCategoryIds.add(id);
      seenCategoryTitles.add(title);
      return true;
    });

    this.categoryHomeList = [
      { categoryTitle: 'همه کالاها', categoryId: -1 },
      ...visibleCategories
    ];

    this.applySelectedCategory(this.cartegoryId);
    } catch {
      this.categoryHomeList = [{ categoryTitle: 'همه کالاها', categoryId: -1 }];
      this.categoriesError = true;
      this.utilService.showNotify('دریافت دسته‌بندی‌ها ناموفق بود', 'error');
    } finally {
      this.categoriesLoading = false;
      this.changeDetectorRef.markForCheck();
    }
  }

  retryLoadCategories(): void { this.getCategoriess(); }

  private applySelectedCategory(categoryId: number): void {
    const selected = this.categoryHomeList.find((category: any) => category.categoryId == categoryId) ?? this.categoryHomeList[0];
    const categoryTitle = selected?.categoryTitle ?? 'همه کالاها';
    this.title.set(categoryTitle);
    const pageTitle = categoryId > 0
      ? `${categoryTitle} | خرید لوازم‌یدکی مینی‌بوس سیترا`
      : 'خرید لوازم‌یدکی مینی‌بوس سیترا | همه محصولات سیترالند';
    const description = categoryId > 0
      ? `مشاهده و خرید محصولات دسته ${categoryTitle}؛ قطعات و لوازم‌یدکی مینی‌بوس سیترا از فروشگاه سیترالند.`
      : 'مشاهده و خرید انواع قطعات و لوازم‌یدکی مینی‌بوس سیترا از فروشگاه سیترالند.';
    const path = categoryId > 0 ? `/product-cartegory/${categoryId}` : '/product-cartegory';
    const canonicalUrl = `https://www.sitraland.com${path}`;
    this.pageTitle.setTitle(pageTitle);
    this.meta.updateTag({ name: 'description', content: description });
    this.meta.updateTag({ property: 'og:title', content: pageTitle });
    this.meta.updateTag({ property: 'og:description', content: description });
    this.meta.updateTag({ property: 'og:type', content: 'website' });
    this.meta.updateTag({ property: 'og:url', content: canonicalUrl });
    this.meta.updateTag({ name: 'robots', content: 'index,follow' });
    let canonical = document.querySelector('link[rel="canonical"]') as HTMLLinkElement | null;
    if (!canonical) {
      canonical = document.createElement('link');
      canonical.setAttribute('rel', 'canonical');
      document.head.appendChild(canonical);
    }
    canonical.href = canonicalUrl;
  }

  loadProducts(event: any): void {
    this.lastLazyEvent = event ?? this.lastLazyEvent;

    const first = this.lastLazyEvent.first || 0;
    const rows = this.lastLazyEvent.rows || 16;
    const page = Math.floor(first / rows) + 1;

    // The paginator of the data view follows the page that is shown.
    this.firstRecord = first;

    const requestId = ++this.loadRequestId;
    this.productsError = false;

    // PrimeNG may emit its initial lazy-load event while Angular is still
    // checking the view. Defer the loading flag to avoid changing an *ngIf
    // binding after it has already been checked in the same cycle.
    queueMicrotask(() => {
      if (requestId !== this.loadRequestId) {
        return;
      }
      this.loadingProducts = true;
      this.changeDetectorRef.markForCheck();
    });

    this.mainService.getCategory(
      this.cartegoryId,
      page,
      rows,
      this.searchTerm,
      this.sortField,
      this.sortOrder === -1 ? 'desc' : 'asc'
    ).subscribe({
      next: (res) => {
        if (requestId !== this.loadRequestId) {
          return;
        }

        const nextProducts = res['data'] ?? [];
        const firstImagePath = nextProducts[0]?.imageFolderPath;
        if (firstImagePath) {
          this.preloadLcpImage(this.responsiveImages.url(firstImagePath, 640), 'catalog-lcp');
        }
        this.productList = nextProducts;
        this.productList.forEach((product: any, index: number) => {
          product.index = index + 1;
        });
        this.totalRecords = res['totalCount'] ?? 0;
        this.loadingProducts = false;
        this.changeDetectorRef.markForCheck();
      },
      error: () => {
        if (requestId !== this.loadRequestId) {
          return;
        }

        this.productList = [];
        this.totalRecords = 0;
        this.loadingProducts = false;
        this.productsError = true;
        this.utilService.showNotify('خطا در دریافت اطلاعات', 'error');
        this.changeDetectorRef.markForCheck();
      }
    });
  }

  private preloadLcpImage(url: string, marker: string): void {
    let preload = document.querySelector(`link[data-${marker}-preload]`) as HTMLLinkElement | null;
    if (!preload) {
      preload = document.createElement('link');
      preload.rel = 'preload';
      preload.as = 'image';
      preload.setAttribute('fetchpriority', 'high');
      preload.setAttribute(`data-${marker}-preload`, 'true');
      document.head.appendChild(preload);
    }
    preload.href = url;
  }

  retryLoadProducts(): void {
    this.loadProducts(this.lastLazyEvent);
  }

  onSearch(term: string): void {
    this.search$.next((term ?? '').trim());
  }


  onSortChange(): void {
    const [field, direction] = String(this.sortKey || 'count:desc').split(':');
    this.sortField = field || 'count';
    this.sortOrder = direction === 'asc' ? 1 : -1;
    this.firstRecord = 0;
    this.loadProducts({ first: 0, rows: this.lastLazyEvent.rows || 16 });
  }



  goToProductDetail(id) {
    this.router.navigate(['/product-detail/' + id ]);
  }

  addToCart(id, event?: Event) {
    // The button is inside the card, the card must not open the product.
    if (event) {
      event.stopPropagation();
    }

    try {
      const product = this.productList.find((item: any) => Number(item.productId) === Number(id));
      const availableStock = Number(product?.count) || 0;
      const added = this.cartService.addProduct(id, 1, availableStock);
      if (!added) {
        this.utilService.showNotify('تعداد درخواستی به سقف موجودی این محصول رسیده است.', 'warning');
        return;
      }
      this.utilService.showNotify(`محصول به سبد خریدت اضافه شد `, 'success');
    } catch (error) {
      this.utilService.showNotify('خطا در افزودن به سبد خرید', 'error');
    }
  }

  selectCategory(id) {
    this.cartegoryId = id;
    this.applySelectedCategory(id);
    this.setActiveClassHome(id);
    // A new category always starts at the first page.
    this.firstRecord = 0;
    this.loadProducts({ first: 0, rows: 16 });
  }

  setActiveClassHome(id) {
    // Only the items of the category list, the page has more lists.
    const categoryList = document.getElementById('categoryHomeList');

    if (!categoryList) {
      return;
    }

    categoryList.querySelectorAll('li').forEach(item => {
      item.classList.toggle('active-li-home', +item.getAttribute('data-category-id') == id);
    });
  }

}
