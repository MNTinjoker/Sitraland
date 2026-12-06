import { ChangeDetectorRef, Component, OnDestroy, OnInit, ViewChild, ChangeDetectionStrategy } from '@angular/core';
import { Router } from '@angular/router';
import { Subject } from 'rxjs';
import { debounceTime, distinctUntilChanged } from 'rxjs/operators';
import { environment } from 'src/environments/environment';
import { Table } from 'primeng/table';
import { MainService } from 'src/app/services/main.service';
import { UtilService } from 'src/app/services/util.service';

@Component({
  standalone: false,
  selector: 'app-product-list',
  templateUrl: './product-list.component.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrls: ['./product-list.component.css']
})
export class ProductListComponent implements OnInit, OnDestroy {
  @ViewChild(('dt')) dt!: Table;

  constructor(
    private changeDetectorRef: ChangeDetectorRef,
    private router: Router,
    private utilService: UtilService,
    private mainService: MainService,
  ) { }

  productList: any = [];
  server: string = environment.url + '/images/';
  totalRecords: number = 0;
  loading: boolean = false;
  loadError = false;
  searchTerm: string = '';
  lastLazyEvent: any = { first: 0, rows: 10 };
  private search$ = new Subject<string>();
  private loadRequestId = 0;

  ngOnInit() {
    this.search$
      .pipe(debounceTime(400), distinctUntilChanged())
      .subscribe(term => {
      this.changeDetectorRef.markForCheck();
        this.searchTerm = term;
        this.lastLazyEvent = { ...this.lastLazyEvent, first: 0 };
        this.loadProducts(this.lastLazyEvent);
      });

    this.loadProducts(this.lastLazyEvent);
  }

  ngOnDestroy() {
    this.loadRequestId++;
    this.search$.complete();
  }

  onSearch(value: string) {
    this.search$.next(value || '');
  }

  async loadProducts(event: any) {
    this.lastLazyEvent = event || this.lastLazyEvent;
    const requestId = ++this.loadRequestId;

    const first = this.lastLazyEvent.first || 0;
    const rows = this.lastLazyEvent.rows || 10;
    const page = Math.floor(first / rows) + 1;

    this.loading = true;
    this.loadError = false;
    this.changeDetectorRef.markForCheck();
    try {
      let data = await this.mainService.getProducts(
        page,
        rows,
        this.searchTerm,
        this.lastLazyEvent.sortField,
        this.lastLazyEvent.sortOrder !== undefined ? this.lastLazyEvent.sortOrder.toString() : undefined
      ).toPromise();

      if (requestId !== this.loadRequestId) return;

      this.productList = data['data'] || [];
      this.totalRecords = data['totalCount'] || 0;
      this.productList.forEach((element: { fldIsActiveTitle: string; isActive: any; }) => {
        element.fldIsActiveTitle = element.isActive ? "فعال" : "غیر فعال";
      });
    } catch (error) {
      if (requestId === this.loadRequestId) {
        this.productList = [];
        this.totalRecords = 0;
        this.loadError = true;
        this.utilService.showNotify('خطا در دریافت اطلاعات', 'error');
      }
    } finally {
      if (requestId === this.loadRequestId) {
        this.loading = false;
        this.changeDetectorRef.markForCheck();
      }
    }
  }

  retryLoadProducts(): void { this.loadProducts(this.lastLazyEvent); }

  goToProductConfig(id: string) {
    this.router.navigate(['/admin/product-config/' + id]);
  }

  deactivateProduct(id: any) {
    this.utilService.sweetAlert({
      message: "محصول فقط از دید مشتریان پنهان می‌شود و اطلاعات، تصاویر و سوابق سفارش آن باقی می‌ماند. ادامه می‌دهید؟"
    }).then(async check => {
      if (!check.value) return;
      try {
        await this.mainService.deactivateProduct(id).toPromise();
        this.utilService.showNotify('محصول غیرفعال شد و از فروشگاه پنهان شد', 'success');
        this.loadProducts(this.lastLazyEvent);
      } catch (error) {
        this.utilService.showNotify('غیرفعال‌سازی محصول انجام نشد', 'error');
      }
    });
  }

  activateProduct(id: any) {
    this.utilService.sweetAlert({
      message: "محصول دوباره برای مشتریان در فروشگاه نمایش داده می‌شود. ادامه می‌دهید؟"
    }).then(async check => {
      if (!check.value) return;
      try {
        await this.mainService.activateProduct(id).toPromise();
        this.utilService.showNotify('محصول دوباره فعال و در فروشگاه نمایش داده می‌شود', 'success');
        this.loadProducts(this.lastLazyEvent);
      } catch (error) {
        this.utilService.showNotify('فعال‌سازی محصول انجام نشد', 'error');
      }
    });
  }

  deleteProduct(id: any) {
    this.utilService.sweetAlert({
      message: "این عملیات محصول و تصاویر آن را برای همیشه حذف می‌کند و قابل بازگشت نیست. اطلاعات ثبت‌شده در سوابق سفارش مشتریان حفظ می‌شود. آیا از حذف دائمی مطمئن هستید؟"
    }).then(async check => {
      if (!check.value) return;
      try {
        await this.mainService.deleteProduct(id).toPromise();
        this.utilService.showNotify('محصول به‌صورت دائمی حذف شد', 'success');
        this.loadProducts(this.lastLazyEvent);
      } catch (error) {
        this.utilService.showNotify('حذف دائمی محصول انجام نشد', 'error');
      }
    });
  }

  goToConfg() {
    this.router.navigate(['admin/product-config/-1'])
  }
}
