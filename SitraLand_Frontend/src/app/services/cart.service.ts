import { Injectable } from '@angular/core';
import { BehaviorSubject } from 'rxjs';

export interface CartOrder {
  id: number;
  Number: number;
  [key: string]: any;
}

@Injectable({
  providedIn: 'root'
})
export class CartService {
  private readonly storageKey = 'products';
  private readonly countSubject = new BehaviorSubject<number>(0);
  readonly count$ = this.countSubject.asObservable();

  constructor() {
    this.refreshCount();
  }

  getCount(): number {
    return this.countSubject.value;
  }

  private readOrders(): CartOrder[] {
    try {
      const raw = localStorage.getItem(this.storageKey);
      if (!raw) {
        return [];
      }

      const data = JSON.parse(raw);
      if (!data || !Array.isArray(data.orders)) {
        return [];
      }

      return data.orders;
    } catch {
      return [];
    }
  }

  private writeOrders(orders: CartOrder[]): void {
    if (!orders || orders.length === 0) {
      localStorage.removeItem(this.storageKey);
      this.countSubject.next(0);
      return;
    }

    localStorage.setItem(this.storageKey, JSON.stringify({ orders }));
    this.countSubject.next(orders.length);
  }

  refreshCount(): void {
    this.countSubject.next(this.readOrders().length);
  }

  getOrders(): CartOrder[] {
    return this.readOrders();
  }

  addProduct(id: number, quantity: number = 1, maxQuantity: number = Number.POSITIVE_INFINITY): boolean {
    const safeQuantity = Number(quantity);
    const safeMaximum = Number(maxQuantity);
    if (!Number.isInteger(safeQuantity) || safeQuantity < 1 || safeMaximum < 1) {
      return false;
    }

    const orders = this.readOrders();
    const index = orders.findIndex(x => x.id == id);
    const currentQuantity = index !== -1 ? Math.max(0, Number(orders[index]['Number']) || 0) : 0;

    if (currentQuantity + safeQuantity > safeMaximum) {
      return false;
    }

    if (index !== -1) {
      orders[index]['Number'] = currentQuantity + safeQuantity;
    } else {
      orders.push({ id, Number: safeQuantity });
    }

    this.writeOrders(orders);
    return true;
  }

  removeProduct(id: number): void {
    const orders = this.readOrders().filter(x => x.id != id);
    this.writeOrders(orders);
  }

  setOrders(orders: CartOrder[]): void {
    this.writeOrders(Array.isArray(orders) ? orders : []);
  }

  clear(): void {
    this.writeOrders([]);
  }
}
