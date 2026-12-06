import { ChangeDetectionStrategy, ChangeDetectorRef, Component, OnInit } from '@angular/core';
import { MainService } from 'src/app/services/main.service';
import { UtilService } from 'src/app/services/util.service';

@Component({
  standalone: false,
  selector: 'app-admin-custom-collections',
  templateUrl: './custom-collections.component.html',
  styleUrls: ['./custom-collections.component.css'],
  changeDetection: ChangeDetectionStrategy.Eager
})
export class AdminCustomCollectionsComponent implements OnInit {
  collections: any[] = [];
  allProducts: any[] = [];
  products: any[] = [];
  selectedProductIds: number[] = [];
  model: any = this.emptyModel();
  loading = true;
  saving = false;
  loadingProducts = false;
  search = '';
  private productsRequestId = 0;

  constructor(
    private main: MainService,
    private util: UtilService,
    private cdr: ChangeDetectorRef
  ) {}

  ngOnInit(): void {
    void this.load();
    // Load the complete product list as soon as the page opens, not only after typing.
    void this.loadProducts();
  }

  emptyModel(): any {
    return { id: 0, title: '', subtitle: '', isActive: true, sortOrder: 0, displayMode: 'carousel' };
  }

  async load(): Promise<void> {
    this.loading = true;
    try {
      const r: any = await this.main.getAdminCustomCollections().toPromise();
      this.collections = Array.isArray(r?.data) ? r.data : [];
    } catch {
      this.util.showNotify('دریافت مجموعه‌ها ناموفق بود.', 'error');
    } finally {
      this.loading = false;
      this.cdr.markForCheck();
    }
  }

  async loadProducts(): Promise<void> {
    const requestId = ++this.productsRequestId;
    this.loadingProducts = true;
    const pageSize = 200;
    const loaded: any[] = [];

    try {
      const first: any = await this.main.getProducts(1, pageSize).toPromise();
      if (requestId !== this.productsRequestId) return;

      const firstPage = Array.isArray(first?.data) ? first.data : [];
      loaded.push(...firstPage);
      const totalCount = Math.max(loaded.length, Number(first?.totalCount ?? first?.TotalCount ?? loaded.length) || 0);
      const pageCount = Math.ceil(totalCount / pageSize);

      for (let page = 2; page <= pageCount; page++) {
        const response: any = await this.main.getProducts(page, pageSize).toPromise();
        if (requestId !== this.productsRequestId) return;
        const pageProducts = Array.isArray(response?.data) ? response.data : [];
        if (!pageProducts.length) break;
        loaded.push(...pageProducts);
      }

      if (requestId === this.productsRequestId) {
        this.allProducts = loaded;
        this.filterProducts(this.search);
      }
    } catch {
      if (requestId === this.productsRequestId) {
        this.allProducts = loaded;
        this.filterProducts(this.search);
        this.util.showNotify('دریافت محصولات ناموفق بود.', 'error');
      }
    } finally {
      if (requestId === this.productsRequestId) {
        this.loadingProducts = false;
        this.cdr.markForCheck();
      }
    }
  }

  filterProducts(value: string = this.search): void {
    this.search = value || '';
    const term = this.search.trim().toLocaleLowerCase();
    this.products = term
      ? this.allProducts.filter(product =>
          String(product?.productName || '').toLocaleLowerCase().includes(term) ||
          String(product?.productDescription || '').toLocaleLowerCase().includes(term))
      : [...this.allProducts];
    this.cdr.markForCheck();
  }

  create(): void {
    this.model = this.emptyModel();
    this.selectedProductIds = [];
    this.filterProducts('');
  }

  edit(x: any): void {
    this.model = {
      id: x.id,
      title: x.title,
      subtitle: x.subtitle || '',
      isActive: x.isActive,
      sortOrder: x.sortOrder,
      displayMode: x.displayMode || 'carousel'
    };
    this.selectedProductIds = [...(x.productIds || [])];
    this.filterProducts('');
  }

  toggleProduct(id: number, checked: boolean): void {
    this.selectedProductIds = checked
      ? [...new Set([...this.selectedProductIds, id])]
      : this.selectedProductIds.filter(x => x !== id);
  }

  isSelected(id: number): boolean {
    return this.selectedProductIds.includes(id);
  }

  async save(): Promise<void> {
    if (this.saving || !this.model.title.trim()) {
      this.util.showNotify('عنوان مجموعه را وارد کنید.', 'warning');
      return;
    }
    this.saving = true;
    try {
      const r: any = await this.main.saveCustomCollection(this.model).toPromise();
      const id = Number(r?.data || this.model.id);
      if (!id) throw new Error('ذخیره مجموعه ناموفق بود.');
      await this.main.setCollectionProducts(id, this.selectedProductIds).toPromise();
      await this.load();
      this.util.showNotify('مجموعه ذخیره شد.', 'success');
      this.model = this.emptyModel();
      this.selectedProductIds = [];
    } catch (e: any) {
      this.util.showNotify(e?.error?.message || e?.message || 'ذخیره مجموعه ناموفق بود.', 'error');
    } finally {
      this.saving = false;
      this.cdr.markForCheck();
    }
  }

  async remove(x: any): Promise<void> {
    const c = await this.util.sweetAlert({
      message: 'این مجموعه و ارتباط محصولات آن حذف شود؟ محصولات و دسته‌بندی‌های اصلی حذف نمی‌شوند.'
    });
    if (!c?.value) return;
    try {
      await this.main.deleteCustomCollection(x.id).toPromise();
      await this.load();
      this.util.showNotify('مجموعه حذف شد.', 'success');
    } catch (e: any) {
      this.util.showNotify(e?.error?.message || 'حذف مجموعه ناموفق بود.', 'error');
    }
  }

  reset(): void {
    this.model = this.emptyModel();
    this.selectedProductIds = [];
    this.filterProducts('');
  }
}
