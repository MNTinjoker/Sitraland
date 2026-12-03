import { vi } from 'vitest';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ProductListComponent } from './product-list.component';
import { ProductListModule } from './product-list.module';
import { configureTestBed } from 'src/testing/test-helpers';
import { MainService } from 'src/app/services/main.service';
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

  it('keeps the newest product response when requests finish out of order', async () => {
    const olderResponse = new Subject<any>();
    const newerResponse = new Subject<any>();
    const service = TestBed.inject(MainService);
    vi.spyOn(service, 'getProducts').mockReturnValueOnce(
      olderResponse.asObservable());
    vi.spyOn(service, 'getProducts').mockReturnValueOnce(newerResponse.asObservable());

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