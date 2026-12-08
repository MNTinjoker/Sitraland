import { vi } from 'vitest';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ProductConfigComponent } from './product-config.component';
import { ProductConfigModule } from './product-config.module';
import { configureTestBed } from 'src/testing/test-helpers';
import { UtilService } from 'src/app/services/util.service';
import { MainService } from 'src/app/services/main.service';
import { ImageOptimizationService } from 'src/app/services/image-optimization.service';
import { of, Subject } from 'rxjs';

describe('ProductConfigComponent', () => {
  let component: ProductConfigComponent;
  let fixture: ComponentFixture<ProductConfigComponent>;

  beforeEach(async () => {
    configureTestBed(ProductConfigComponent, ProductConfigModule);
    await TestBed.compileComponents();
  });

  beforeEach(() => {
    const mainService = TestBed.inject(MainService);
    vi.spyOn(mainService, 'getAdminCustomCollections').mockReturnValue(of({ data: [] }) as any);
    vi.spyOn(mainService, 'getProductCustomCollections').mockReturnValue(of({ data: [] }) as any);
    vi.spyOn(mainService, 'setProductCustomCollections').mockReturnValue(of({ data: 1 }) as any);
    fixture = TestBed.createComponent(ProductConfigComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('waits for the main image to finish encoding', async () => {
    const file = new File(['image'], 'product.png', { type: 'image/png' });
    const imageOptimization = TestBed.inject(ImageOptimizationService);
    let resolveOptimization: (value: any) => void = () => { };
    vi.spyOn(imageOptimization, 'optimize').mockReturnValue(new Promise(resolve => {
      resolveOptimization = resolve;
    }));
    vi.spyOn(document, 'getElementById').mockReturnValue({ files: [file], value: '' } as any);

    const encoding = component.handleFileInput();
    expect(component.processingMainImage).toBe(true);

    resolveOptimization({
      file,
      dataUrl: 'data:image/png;base64,aW1hZ2U=',
      optimized: false
    });
    await encoding;

    expect(component.processingMainImage).toBe(false);
    expect(component.product.Base64).toBe('aW1hZ2U=');
    expect(component.product.Filename).toBe('product.png');
  });

  it('loads product metadata before the gallery so the main image is marked correctly', async () => {
    const mainService = TestBed.inject(MainService);
    component.product.productId = 42;
    vi.spyOn(mainService, 'getProductForAdmin').mockReturnValue(of({
      data: [{
        productName: 'Product',
        price: 1000,
        count: 3,
        categoryId: 1,
        isActive: true,
        productDescription: 'Description',
        extraDetails: '',
        imageFolderPath: 'Products/main.jpg'
      }]
    }) as any);
    vi.spyOn(mainService, 'getProductGallery').mockReturnValue(of({
      data: [
        'Products/main.jpg',
        'Products/other.jpg'
      ]
    }) as any);

    await component.loadProductAndGallery();

    expect(component.mainImagePath).toBe('Products/main.jpg');
    expect(component.productGallery[0].isMain).toBe(true);
    expect(component.productGallery[1].isMain).toBe(false);
  });

  it('ignores a late product response after navigating to another product', async () => {
    const mainService = TestBed.inject(MainService);
    const firstProduct = new Subject<any>();
    const secondProduct = new Subject<any>();
    vi.spyOn(mainService, 'getProductForAdmin')
      .mockReturnValueOnce(firstProduct.asObservable() as any)
      .mockReturnValueOnce(secondProduct.asObservable() as any);
    vi.spyOn(mainService, 'getProductGallery').mockReturnValue(of({ data: [] }) as any);

    component.product.productId = 41;
    const firstLoad = component.loadProductAndGallery(41);
    component.product.productId = 42;
    const secondLoad = component.loadProductAndGallery(42);

    secondProduct.next({ data: [{
      productName: 'محصول جدید',
      price: 2000,
      count: 4,
      categoryId: 2,
      isActive: true,
      productDescription: 'توضیح جدید',
      extraDetails: '',
      imageFolderPath: ''
    }] });
    secondProduct.complete();
    await secondLoad;

    firstProduct.next({ data: [{
      productName: 'محصول قدیمی',
      price: 1000,
      count: 1,
      categoryId: 1,
      isActive: false,
      productDescription: 'توضیح قدیمی',
      extraDetails: '',
      imageFolderPath: ''
    }] });
    firstProduct.complete();
    await firstLoad;

    expect(component.product.productId).toBe(42);
    expect(component.product.title).toBe('محصول جدید');
    expect(component.product.price).toBe(2000);
  });

  it('does not save while main image encoding is in progress', async () => {
    component.product = { title: 'محصول', description: 'توضیح', categorySelected: 1 };
    component.processingMainImage = true;
    const saveSpy = vi.spyOn(TestBed.inject(MainService), 'saveProduct');

    await component.saveProduct();

    expect(saveSpy).not.toHaveBeenCalled();
    expect(component.submit).toBe(false);
  });
});