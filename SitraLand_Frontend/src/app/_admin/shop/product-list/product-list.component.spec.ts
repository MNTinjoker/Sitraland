import { vi } from 'vitest';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ProductListComponent } from './product-list.component';
import { ProductListModule } from './product-list.module';
import { configureTestBed } from 'src/testing/test-helpers';
import { MainService } from 'src/app/services/main.service';
import { UtilService } from 'src/app/services/util.service';
import { Subject } from 'rxjs';

describe('ProductListComponent', () => {
  let component: ProductListComponent;
  let fixture: ComponentFixture<ProductListComponent>;

  beforeEach(async () => {
    configureTestBed(ProductListComponent, ProductListModule);
    await TestBed.compileComponents();
  });

  beforeEach(() => {
    fixture = TestBed.createComponent(ProductListComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('prevents opening duplicate destructive confirmations for the same product', async () => {
    let resolveConfirmation: (value: any) => void = () => { };
    const confirmation = new Promise(resolve => { resolveConfirmation = resolve; });
    const sweetAlert = vi.spyOn(TestBed.inject(UtilService), 'sweetAlert')
      .mockReturnValue(confirmation as any);

    const firstAction = component.deactivateProduct(73);
    const duplicateAction = component.deactivateProduct(73);

    expect(sweetAlert).toHaveBeenCalledTimes(1);
    expect(component.isProductBusy(73)).toBe(true);

    resolveConfirmation({ value: false });
    await Promise.all([firstAction, duplicateAction]);

    expect(component.isProductBusy(73)).toBe(false);
  });

  it('keeps the newest product response when requests finish out of order', async () => {
    const olderResponse = new Subject<any>();
    const newerResponse = new Subject<any>();
    const service = TestBed.inject(MainService);
    vi.spyOn(service, 'getProducts')
      .mockReturnValueOnce(olderResponse.asObservable())
      .mockReturnValueOnce(newerResponse.asObservable());

    const olderRequest = component.loadProducts({ first: 0, rows: 10 });
    const newerRequest = component.loadProducts({ first: 10, rows: 10 });

    newerResponse.next({ data: [{ productName: 'جدید', isActive: true }], totalCount: 1 });
    newerResponse.complete();
    await newerRequest;

    olderResponse.next({ data: [{ productName: 'قدیمی', isActive: false }], totalCount: 1 });
    olderResponse.complete();
    await olderRequest;

    expect(component.productList[0].productName).toBe('جدید');
    expect(component.loading).toBe(false);
  });
});