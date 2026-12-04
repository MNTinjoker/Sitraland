import { CartService } from './cart.service';

describe('CartService', () => {
  let service: CartService;

  beforeEach(() => {
    localStorage.removeItem('products');
    service = new CartService();
  });

  it('adds a product when the requested quantity stays within stock', () => {
    expect(service.addProduct(12, 1, 2)).toBeTrue();
    expect(service.addProduct(12, 1, 2)).toBeTrue();
    expect(service.getOrders()).toEqual([{ id: 12, Number: 2 }]);
  });

  it('does not increase a product beyond available stock', () => {
    expect(service.addProduct(12, 2, 2)).toBeTrue();

    expect(service.addProduct(12, 1, 2)).toBeFalse();
    expect(service.getOrders()).toEqual([{ id: 12, Number: 2 }]);
  });

  it('does not add an unavailable product', () => {
    expect(service.addProduct(12, 1, 0)).toBeFalse();
    expect(service.getOrders()).toEqual([]);
  });
});
