import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Observable, of } from 'rxjs';
import { ProductDetailComponent } from './product-detail.component';
import { ProductDetailModule } from './product-detail.module';
import { configureTestBed } from 'src/testing/test-helpers';
import { MainService } from 'src/app/services/main.service';
import { UtilService } from 'src/app/services/util.service';

describe('ProductDetailComponent', () => {
  let component: ProductDetailComponent;
  let fixture: ComponentFixture<ProductDetailComponent>;
  let mainService: jasmine.SpyObj<MainService>;

  beforeEach(async () => {
    mainService = jasmine.createSpyObj<MainService>('MainService', ['getProduct', 'getProductGallery']);
    mainService.getProductGallery.and.returnValue(of({ data: [] }) as any);

    configureTestBed(ProductDetailComponent, ProductDetailModule);
    TestBed.overrideProvider(MainService, { useValue: mainService });
    TestBed.overrideProvider(UtilService, { useValue: jasmine.createSpyObj('UtilService', ['showNotify']) });
    await TestBed.compileComponents();
  });

  beforeEach(() => {
    fixture = TestBed.createComponent(ProductDetailComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('keeps the newest product when an older route request resolves last', async () => {
    const pending: { [id: number]: any } = {};
    mainService.getProduct.and.callFake((id: number) => new Observable(observer => {
      pending[id] = observer;
    }) as any);

    const olderRequest = component.loadProduct(1);
    const newerRequest = component.loadProduct(2);

    pending[2].next({ data: [{ productId: 2, productName: 'محصول جدید', categoryId: 3 }] });
    pending[2].complete();
    await newerRequest;

    pending[1].next({ data: [{ productId: 1, productName: 'محصول قدیمی', categoryId: 2 }] });
    pending[1].complete();
    await olderRequest;

    expect(component.productId).toBe(2);
    expect(component.productDetail.productId).toBe(2);
    expect(component.productDetail.productName).toBe('محصول جدید');
    expect(mainService.getProductGallery).toHaveBeenCalledOnceWith(2);
  });
});
