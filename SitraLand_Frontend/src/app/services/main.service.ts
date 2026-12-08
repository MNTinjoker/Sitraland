import { Injectable } from '@angular/core';
import { HttpClient, HttpHeaders, HttpParams } from '@angular/common/http';
import { environment } from '../../environments/environment';
import { NotifierService } from 'angular-notifier';

@Injectable({ providedIn: 'root' })
export class MainService {
  constructor(private http: HttpClient, notifier: NotifierService) { this.notifier = notifier; }
  notifier: any;
  url = environment.url;
  private jsonHeaders = { headers: new HttpHeaders({ 'Content-Type': 'application/json' }) };

  showNotify(message: string, type: string) { this.notifier.notify(type, message); }
  signUp(data) { return this.http.post(this.url + '/api/account/signUp', data, this.jsonHeaders); }
  login(data) { return this.http.post(this.url + '/api/account/login', data, this.jsonHeaders); }
  getRoles() { return this.http.get(this.url + '/api/account/getRoles', this.jsonHeaders); }
  GetRoleBasedUsers(role) { return this.http.get(this.url + '/api/account/GetRoleBasedUsers/' + role, this.jsonHeaders); }
  addRoleToUser(data) { return this.http.post(this.url + '/api/account/addRoleToUser', data, this.jsonHeaders); }
  adminResetPassword(data) { return this.http.post(this.url + '/api/account/adminResetPassword', data, this.jsonHeaders); }

  // Products
  saveProduct(data) { return this.http.post(this.url + '/api/products/saveProduct', data, this.jsonHeaders); }
  getCategories() { return this.http.get<any>(this.url + '/api/products/getCategories', this.jsonHeaders); }
  getProducts(page: number = 1, pageSize: number = 10, search?: string, sortField?: string, sortOrder?: string) {
    let params = new HttpParams().set('page', page).set('pageSize', pageSize);
    if (search) params = params.set('search', search);
    if (sortField) { params = params.set('sortField', sortField); params = params.set('sortOrder', sortOrder === '-1' ? 'desc' : 'asc'); }
    return this.http.get<any>(this.url + '/api/products/getProducts', { ...this.jsonHeaders, params });
  }
  deactivateProduct(productId: any) { return this.http.post<any>(this.url + '/api/products/deactivateProduct/' + productId, {}, this.jsonHeaders); }
  activateProduct(productId: any) { return this.http.post<any>(this.url + '/api/products/activateProduct/' + productId, {}, this.jsonHeaders); }
  deleteProduct(productId: any) { return this.http.post<any>(this.url + '/api/products/deleteProduct/' + productId, {}, this.jsonHeaders); }
  getCategory(categoryId: any, page: number = 1, pageSize: number = 16, search?: string, sortField?: string, sortOrder?: string) {
    let params = new HttpParams().set('page', page).set('pageSize', pageSize);
    if (search) params = params.set('search', search);
    if (sortField) params = params.set('sortField', sortField);
    if (sortOrder) params = params.set('sortOrder', sortOrder);
    return this.http.get<any>(this.url + '/api/products/getCategory/' + categoryId, { params, ...this.jsonHeaders });
  }
  getProduct(productId: any) { return this.http.get<any>(this.url + '/api/products/getProduct/' + productId, this.jsonHeaders); }
  getProductForAdmin(productId: any) { return this.http.get<any>(this.url + '/api/products/getProductForAdmin/' + productId, this.jsonHeaders); }
  getProductGallery(productId: any) { return this.http.get<any>(this.url + '/api/products/getProductGallery/' + productId, this.jsonHeaders); }
  saveProductGallery(data: any) { return this.http.post(this.url + '/api/products/saveProductGallery', data, this.jsonHeaders); }
  deleteProductGalleryImage(productId: number, imagePath: string) { return this.http.post<any>(this.url + '/api/products/deleteProductGalleryImage', { productId, imagePath }, this.jsonHeaders); }
  setMainGalleryImage(productId: number, imagePath: string) { return this.http.post<any>(this.url + '/api/products/setMainGalleryImage', { productId, imagePath }, this.jsonHeaders); }
  getCustomCollections() { return this.http.get<any>(this.url + '/api/customCollections/public', this.jsonHeaders); }
  getAdminCustomCollections() { return this.http.get<any>(this.url + '/api/customCollections/admin', this.jsonHeaders); }
  saveCustomCollection(data: any) { return this.http.post<any>(this.url + '/api/customCollections/save', data, this.jsonHeaders); }
  deleteCustomCollection(id: number) { return this.http.post<any>(this.url + '/api/customCollections/delete/' + id, {}, this.jsonHeaders); }
  setCollectionProducts(collectionId: number, productIds: number[]) { return this.http.post<any>(this.url + '/api/customCollections/' + collectionId + '/products', { productIds }, this.jsonHeaders); }
  getProductCustomCollections(productId: number) { return this.http.get<any>(this.url + '/api/customCollections/product/' + productId, this.jsonHeaders); }
  setProductCustomCollections(productId: number, collectionIds: number[]) { return this.http.post<any>(this.url + '/api/customCollections/product/' + productId, { collectionIds }, this.jsonHeaders); }
  getSiteSettings() { return this.http.get<any>(this.url + '/api/siteSettings/getSettings', this.jsonHeaders); }
  saveSiteSetting(data: any) { return this.http.post<any>(this.url + '/api/siteSettings/saveSetting', data, this.jsonHeaders); }
  getImageMigrationInventory() { return this.http.get<any>(this.url + '/api/imageMigrationAdmin/inventory', this.jsonHeaders); }
  getImageForMigration(path: string) { const safePath = path.split('/').map(part => encodeURIComponent(part)).join('/'); return this.http.get(this.url + '/images/' + safePath, { responseType: 'blob' }); }
  migrateImageToWebp(sourcePath: string, imageBase64: string) { return this.http.post<any>(this.url + '/api/imageMigrationAdmin/processImage', { sourcePath, imageBase64 }, this.jsonHeaders); }
  saveResponsiveVariants(sourcePath: string, variants: Array<{ width: number; imageBase64: string }>) { return this.http.post<any>(this.url + '/api/imageMigrationAdmin/processResponsiveVariants', { sourcePath, variants }, this.jsonHeaders); }
  saveCategory(data: any) { return this.http.post<any>(this.url + '/api/products/saveCategory', data, this.jsonHeaders); }
  getBasket(basketCode: any) { return this.http.get<any>(this.url + '/api/basket/getBasket/' + basketCode, this.jsonHeaders); }
  getCustomerOrders(page: number = 1, pageSize: number = 10, status?: number) {
    let params = new HttpParams().set('page', page).set('pageSize', pageSize);
    if (status !== undefined && status !== null && status > -1) params = params.set('status', status);
    return this.http.get<any>(this.url + '/api/basket/myOrders', { ...this.jsonHeaders, params });
  }
  getCustomerBasket(basketCode: string) { return this.http.get<any>(this.url + '/api/basket/myOrder/' + encodeURIComponent(basketCode), this.jsonHeaders); }
  cart(productIds: any) { return this.http.post<any>(this.url + '/api/basket/getBasketProducts', productIds, this.jsonHeaders); }
  saveOrder(data: any) { return this.http.post(this.url + '/api/basket/saveBasket', data, this.jsonHeaders); }
  getAllBasket(page: number = 1, pageSize: number = 10, status?: number, search?: string) {
    let params = new HttpParams().set('page', page).set('pageSize', pageSize);
    if (status !== undefined && status !== null && status > -1) params = params.set('status', status);
    if (search) params = params.set('search', search);
    return this.http.get(this.url + '/api/basket/getAllBasket', { ...this.jsonHeaders, params });
  }
  sendOrderConfirm(id) { return this.http.post(this.url + '/api/basket/sendOrderConfirm/' + id, {}, this.jsonHeaders); }
  cancelBasket(id: number) { return this.http.post(this.url + '/api/basket/cancelBasket/' + id, {}, this.jsonHeaders); }
}
