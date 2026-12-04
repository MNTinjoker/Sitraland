import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ProductCarouselComponent } from './product-carousel.component';
import { ProductCarouselModule } from './product-carousel.module';
import { configureTestBed } from 'src/testing/test-helpers';
import { CartService } from 'src/app/services/cart.service';
import { UtilService } from 'src/app/services/util.service';

describe('ProductCarouselComponent', () => {
  let component: ProductCarouselComponent;
  let fixture: ComponentFixture<ProductCarouselComponent>;

  beforeEach(async () => {
    configureTestBed(ProductCarouselComponent, ProductCarouselModule);
    await TestBed.compileComponents();
  });

  beforeEach(() => {
    fixture = TestBed.createComponent(ProductCarouselComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('passes the current stock limit to the cart service', () => {
    const cart = TestBed.inject(CartService);
    vi.spyOn(cart, 'addProduct').mockReturnValue(true);
    vi.spyOn(TestBed.inject(UtilService), 'showNotify');
    component.allItemList = [{ productId: 8, count: 3 }];

    component.addToCart(8);

    expect(cart.addProduct).toHaveBeenCalledWith(8, 1, 3);
  });

  it('does not add an unavailable product', () => {
    const cart = TestBed.inject(CartService);
    vi.spyOn(cart, 'addProduct');
    vi.spyOn(TestBed.inject(UtilService), 'showNotify');
    component.allItemList = [{ productId: 8, count: 0 }];

    component.addToCart(8);

    expect(cart.addProduct).not.toHaveBeenCalled();
  });
});