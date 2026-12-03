import { vi } from 'vitest';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { CartService } from '../services/cart.service';
import { MainService } from 'src/app/services/main.service';
import { BasketComponent } from './basket.component';
import { BasketModule } from './basket.module';
import { configureTestBed } from 'src/testing/test-helpers';

describe('BasketComponent', () => {
  let component: BasketComponent;
  let fixture: ComponentFixture<BasketComponent>;

  beforeEach(async () => {
    configureTestBed(BasketComponent, BasketModule);
    await TestBed.compileComponents();
  });

  beforeEach(() => {
    fixture = TestBed.createComponent(BasketComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('keeps unavailable products visible and blocks checkout', async () => {
    vi.spyOn(TestBed.inject(CartService), 'getOrders').mockReturnValue([
      { id: 1, Number: 2 },
      { id: 99, Number: 1 }
    ] as any);
    vi.spyOn(TestBed.inject(MainService), 'cart').mockReturnValue(of([
      [{ productId: 1, productName: 'Product A', count: 5, price: 100 }],
      []
    ]) as any);

    await component.getCartDetail();

    expect(component.cartDetail).toHaveLength(2);
    expect(component.cartDetail[1].unavailable).toBe(true);
    expect(component.unavailableItemsCount).toBe(1);
    expect(component.hasCheckoutIssues).toBe(true);
  });

  it('allows checkout after quantity is reduced to current stock', async () => {
    const orders = [{ id: 1, Number: 3 }];
    vi.spyOn(TestBed.inject(CartService), 'getOrders').mockReturnValue(orders as any);
    vi.spyOn(TestBed.inject(CartService), 'setOrders').mockImplementation(() => undefined);
    vi.spyOn(TestBed.inject(MainService), 'cart').mockReturnValue(of([
      [{ productId: 1, productName: 'Product A', count: 2, price: 100 }]
    ]) as any);

    await component.getCartDetail();

    expect(component.stockIssueCount).toBe(1);
    expect(component.hasCheckoutIssues).toBe(true);

    component.eventProduct(1, 2);

    expect(component.cartDetail[0].count).toBe(2);
    expect(component.stockIssueCount).toBe(0);
    expect(component.hasCheckoutIssues).toBe(false);
  });
});
