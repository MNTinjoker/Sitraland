import { ComponentFixture, TestBed } from '@angular/core/testing';
import { OrderDetailComponent } from './order-detail.component';
import { OrderDetailModule } from './order-detail.module';
import { configureTestBed } from 'src/testing/test-helpers';

describe('OrderDetailComponent', () => {
  let component: OrderDetailComponent;
  let fixture: ComponentFixture<OrderDetailComponent>;

  beforeEach(async () => {
    configureTestBed(OrderDetailComponent, OrderDetailModule);
    await TestBed.compileComponents();
  });

  beforeEach(() => {
    fixture = TestBed.createComponent(OrderDetailComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('maps current BasketItems with their saved price and image snapshots', () => {
    const result = component.mapOrderItems({
      items: [{
        productName: 'محصول جدید',
        productId: 12,
        quantity: 2,
        unitPrice: 150000,
        imageFolderPath: 'products/item.jpg'
      }],
      productId: [99],
      count: [8],
      titles: 'محصول قدیمی'
    });

    expect(result).toEqual([{
      productName: 'محصول جدید',
      productId: 12,
      fldCountProduct: 2,
      unitPrice: 150000,
      lineTotal: 300000,
      imageFolderPath: 'products/item.jpg',
      isLegacy: false
    }]);
  });

  it('falls back to legacy product arrays when BasketItems are missing', () => {
    const result = component.mapOrderItems({
      items: [],
      productId: [21, 22],
      count: [3, '4'],
      titles: 'کالای اول، کالای دوم'
    });

    expect(result).toEqual([
      {
        productName: 'کالای اول',
        productId: 21,
        fldCountProduct: 3,
        unitPrice: null,
        lineTotal: null,
        imageFolderPath: null,
        isLegacy: true
      },
      {
        productName: 'کالای دوم',
        productId: 22,
        fldCountProduct: 4,
        unitPrice: null,
        lineTotal: null,
        imageFolderPath: null,
        isLegacy: true
      }
    ]);
  });

  it('uses safe defaults for missing legacy titles and invalid quantities', () => {
    const result = component.mapOrderItems({
      productId: [31, 32],
      count: ['invalid']
    });

    expect(result.map(item => item.productName)).toEqual(['محصول', 'محصول']);
    expect(result.map(item => item.fldCountProduct)).toEqual([0, 0]);
    expect(result.every(item => item.unitPrice === null && item.imageFolderPath === null)).toBe(true);
  });
});
