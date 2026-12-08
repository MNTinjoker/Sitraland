import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Observable, of } from 'rxjs';
import { ProductDetailComponent } from './product-detail.component';
import { ProductDetailModule } from './product-detail.module';
import { configureTestBed } from 'src/testing/test-helpers';
import { MainService } from 'src/app/services/main.service';
import { UtilService } from 'src/app/services/util.service';
import { CartService } from 'src/app/services/cart.service';

describe('ProductDetailComponent', () => {
  let component: ProductDetailComponent;
  let fixture: ComponentFixture<ProductDetailComponent>;
  let mainService: any;
  let galleryCalls: number[];

  beforeEach(async () => {
    galleryCalls = [];
    mainService = {
      getProduct: () => of({ data: [] }),
      getProductGallery: (id: number) => {
        galleryCalls.push(id);
        return of({ data: [] });
      }
    };

    configureTestBed(ProductDetailComponent, ProductDetailModule);
    TestBed.overrideProvider(MainService, { useValue: mainService });
    TestBed.overrideProvider(UtilService, { useValue: { showNotify: () => { } } });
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
    mainService.getProduct = (id: number) => new Observable<any>(observer => {
      pending[id] = observer;
    });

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
    expect(galleryCalls).toEqual([2]);
  });

  it('renders the primary product image while the optional gallery request is pending', async () => {
    let galleryObserver: any;
    mainService.getProduct = () => of({
      data: [{
        productId: 42,
        productName: 'محصول آزمایشی',
        categoryId: 3,
        imageFolderPath: 'Products/primary.webp'
      }]
    });
    mainService.getProductGallery = (id: number) => {
      galleryCalls.push(id);
      return new Observable<any>(observer => {
        galleryObserver = observer;
      });
    };

    await component.loadProduct(42);

    expect(component.loader).toBe(false);
    expect(component.mainImage).toBe('Products/primary.webp');
    expect(component.galleryImages).toEqual(['Products/primary.webp']);
    expect(galleryCalls).toEqual([42]);

    galleryObserver.next({ data: ['Products/gallery.webp'] });
    galleryObserver.complete();
    await Promise.resolve();

    expect(component.galleryImages).toEqual([
      'Products/primary.webp',
      'Products/gallery.webp'
    ]);
  });

  it('adds the selected quantity without exceeding available stock', () => {
    const cart = TestBed.inject(CartService);
    vi.spyOn(cart, 'addProduct').mockReturnValue(true);
    component.productId = 42;
    component.productDetail = { count: 5, category: '13', price: null };
    component.selectedQuantity = 3;

    component.addToCart();

    expect(cart.addProduct).toHaveBeenCalledWith(42, 3, 5);
  });

  it('clamps the quantity selector to the available stock', () => {
    component.productDetail = { count: 2 };
    component.selectedQuantity = 2;

    component.changeQuantity(1);
    expect(component.selectedQuantity).toBe(2);

    component.changeQuantity(-1);
    expect(component.selectedQuantity).toBe(1);
  });
});