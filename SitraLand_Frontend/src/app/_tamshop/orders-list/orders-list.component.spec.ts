import { vi } from 'vitest';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Subject } from 'rxjs';
import { MainService } from 'src/app/services/main.service';
import { OrdersListComponent } from './orders-list.component';
import { OrdersListModule } from './orders-list.module';
import { configureTestBed } from 'src/testing/test-helpers';

describe('OrdersListComponent', () => {
  let component: OrdersListComponent;
  let fixture: ComponentFixture<OrdersListComponent>;

  beforeEach(async () => {
    configureTestBed(OrdersListComponent, OrdersListModule);
    await TestBed.compileComponents();
  });

  beforeEach(() => {
    fixture = TestBed.createComponent(OrdersListComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('ignores a pending order response after the page is destroyed', async () => {
    const response = new Subject<any>();
    vi.spyOn(TestBed.inject(MainService), 'getAllBasket').mockReturnValue(response.asObservable() as any);

    const request = component.loadOrders({ first: 0, rows: 10 });
    component.ngOnDestroy();

    response.next({ data: [{ basketCode: 'stale-order' }], totalCount: 1 });
    response.complete();
    await request;

    expect(component.ordersList).toEqual([]);
  });
});