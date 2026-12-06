import { Subject } from 'rxjs';
import { vi } from 'vitest';
import { CustomerOrdersComponent } from './customer-orders.component';

describe('CustomerOrdersComponent', () => {
  it('keeps the newest filter response when an older request finishes later', async () => {
    const olderResponse = new Subject<any>();
    const newerResponse = new Subject<any>();
    const mainService = {
      getCustomerOrders: vi.fn()
        .mockReturnValueOnce(olderResponse.asObservable())
        .mockReturnValueOnce(newerResponse.asObservable())
    } as any;
    const router = { navigate: vi.fn() } as any;
    const cdr = { markForCheck: vi.fn() } as any;
    const component = new CustomerOrdersComponent(mainService, router, cdr);

    const olderLoad = component.loadOrders();
    component.selectedStatus = 1;
    const newerLoad = component.loadOrders();

    olderResponse.next({ data: [{ basketCode: 'OLD' }], totalCount: 1 });
    olderResponse.complete();
    newerResponse.next({ data: [{ basketCode: 'NEW' }], totalCount: 1 });
    newerResponse.complete();

    await Promise.all([olderLoad, newerLoad]);

    expect(component.orders).toEqual([{ basketCode: 'NEW' }]);
    expect(component.totalCount).toBe(1);
    expect(component.loading).toBe(false);
  });

  it('ignores a response after the component is destroyed', async () => {
    const response = new Subject<any>();
    const mainService = { getCustomerOrders: vi.fn().mockReturnValue(response.asObservable()) } as any;
    const component = new CustomerOrdersComponent(mainService, { navigate: vi.fn() } as any, { markForCheck: vi.fn() } as any);

    const load = component.loadOrders();
    component.ngOnDestroy();
    response.next({ data: [{ basketCode: 'STALE' }], totalCount: 1 });
    response.complete();
    await load;

    expect(component.orders).toEqual([]);
  });
});
