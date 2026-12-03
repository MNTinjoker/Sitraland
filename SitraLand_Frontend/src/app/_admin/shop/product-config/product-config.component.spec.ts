import { vi } from 'vitest';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ProductConfigComponent } from './product-config.component';
import { ProductConfigModule } from './product-config.module';
import { configureTestBed } from 'src/testing/test-helpers';
import { UtilService } from 'src/app/services/util.service';
import { MainService } from 'src/app/services/main.service';

describe('ProductConfigComponent', () => {
  let component: ProductConfigComponent;
  let fixture: ComponentFixture<ProductConfigComponent>;

  beforeEach(async () => {
    configureTestBed(ProductConfigComponent, ProductConfigModule);
    await TestBed.compileComponents();
  });

  beforeEach(() => {
    fixture = TestBed.createComponent(ProductConfigComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('waits for the main image to finish encoding', async () => {
    const utilService = TestBed.inject(UtilService);
    let resolveEncoding: (value: string) => void = () => { };
    vi.spyOn(utilService, 'getBase64').and.returnValue(new Promise(resolve => {
      resolveEncoding = resolve;
    }));
    const file = new File(['image'], 'product.png', { type: 'image/png' });
    vi.spyOn(document, 'getElementById').and.returnValue({ files: [file], value: '' } as any);

    const encoding = component.handleFileInput();
    expect(component.processingMainImage).toBe(true);

    resolveEncoding('data:image/png;base64,aW1hZ2U=');
    await encoding;

    expect(component.processingMainImage).toBe(false);
    expect(component.product.Base64).toBe('aW1hZ2U=');
    expect(component.product.Filename).toBe('product.png');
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