
import { Router, ActivatedRoute } from '@angular/router';
import { Subscription } from 'rxjs';
import { ChangeDetectorRef, Component, OnInit, OnDestroy, ChangeDetectionStrategy } from '@angular/core';
import { LightboxService } from 'src/app/share/lightbox.service';
import { MainService } from 'src/app/services/main.service';
import { environment } from 'src/environments/environment';
import { UtilService } from 'src/app/services/util.service';
import { ImageOptimizationService } from 'src/app/services/image-optimization.service';
import {
  Bold,
  ClassicEditor,
  EditorConfig,
  Essentials,
  Italic,
  Link,
  Paragraph
} from 'ckeditor5';


export const ValidFormat = ['jpg', 'jpeg', 'png', 'webp', 'ico'];
const MaxImageFileBytes = 10 * 1024 * 1024;
const MaxGalleryImagesPerBatch = 20;

@Component({
  standalone: false,
  selector: 'app-product-config',
  templateUrl: './product-config.component.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrls: ['./product-config.component.css']
})
export class ProductConfigComponent implements OnInit, OnDestroy {
  private routeSubscription?: Subscription;
  private productLoadRequestId = 0;
  files: any = [];
  constructor
    (
      private changeDetectorRef: ChangeDetectorRef,
      private _lightbox: LightboxService,
      private mainService: MainService,
      private router: Router,
      private activeRoute: ActivatedRoute,
      private utilService: UtilService,
      private imageOptimization: ImageOptimizationService
    ) {
    this.product.Filename = '';
    this.files = [];
  }

  element: any
  product: any = [];
  categoryHomeList: any = [];
  serverAddress: string = "";
  public album: any = [];
  filePreview: string = "";
  notShow = true;
  fileType: string = "";
  fileToUpload: any;
  submit: boolean = false;
  productId: any;
  merchantList: any = [];
  productCategoryList: any = [];
  customCollections: any[] = [];
  selectedCustomCollectionIds: number[] = [];
  customGalleryModel: any = [];
  productGallery: any = [];
  mainImagePath: string = '';
  savingGallery = false;
  processingMainImage = false;
  clearMainImageRequested = false;
  pendingGalleryConversions = 0;
  pendingMainResponsiveVariants: Array<{ width: number; imageBase64: string }> = [];
  OptionNgSelected: any;
  OptionNgSelected2: any;
  title: string = "";
  userType: number = 0;
  isShowPhotoGalleryModal: boolean = false;
  editMode: boolean = false;
  productModel: any = {};
  public Editor = ClassicEditor;

  // CKEditor 5 v49 no longer ships pre-built bundles, the editor is composed from its plugins.
  // Phase 2: the editor of the shop is minimal, only bold, italic and link are needed for a driver.
  public editorConfig: EditorConfig = {
    licenseKey: 'GPL',
    plugins: [
      Essentials,
      Paragraph,
      Bold,
      Italic,
      Link
    ],
    toolbar: [
      'bold',
      'italic',
      'link'
    ]
  };

  ngOnInit() {
    this.serverAddress = environment.url + '/images/';
    void this.getCategoriess();
    void this.loadCustomCollections();

    this.OptionNgSelected = { multiple: false, tags: false };
    this.OptionNgSelected2 = { multiple: false, tags: false };

    // Angular reuses this editor when only the product ID changes. Always reset
    // the editor and load the route's product instead of relying on the first snapshot.
    this.routeSubscription = this.activeRoute.paramMap.subscribe(params => {
      const parsedId = Number(params.get('id'));
      const productId = Number.isInteger(parsedId) && parsedId > 0 ? parsedId : -1;
      this.initializeProduct(productId);
    });
  }

  ngOnDestroy(): void {
    this.productLoadRequestId++;
    this.routeSubscription?.unsubscribe();
  }

  private initializeProduct(productId: number): void {
    const requestId = ++this.productLoadRequestId;
    this.product = {
      productId,
      Filename: '',
      Base64: '',
      categorySelected: null,
      price: null,
      count: null,
      isActive: false,
      title: '',
      description: '',
      extraDetail: ''
    };
    this.title = productId === -1 ? 'ساخت محصول' : 'ویرایش محصول';
    this.editMode = false;
    this.mainImagePath = '';
    this.fileToUpload = null;
    this.pendingMainResponsiveVariants = [];
    this.fileType = '';
    this.clearMainImageRequested = false;
    this.notShow = true;
    this.productGallery = [];
    this.customGalleryModel = [];
    this.pendingGalleryConversions = 0;
    this.isShowPhotoGalleryModal = false;
    this.selectedCustomCollectionIds = [];
    this.changeDetectorRef.markForCheck();

    if (productId !== -1) {
      void this.loadProductAndGallery(productId, requestId);
    }
  }


  // Load product metadata before its gallery so the main-image marker uses the current image path.
  async loadProductAndGallery(productId = this.product.productId, requestId = ++this.productLoadRequestId) {
    await this.getProduct(productId, requestId);
    if (requestId !== this.productLoadRequestId) return;
    await this.getProductImage(productId, requestId);
  }


  open(src: any, isVideo = false): void {
    if (src == 1) {
      this.utilService.showNotify('برای مشاهده لطفا ابتدا ذخیره کنید', 'warning');
      return
    }
    if (isVideo) {
      window.open(src, '_blank');

      return
    }
    this.album = [];
    const album = {
      src: src
    }
    this.album.push(album);
    this._lightbox.open(this.album, 0);
  }

  close(): void {
    this._lightbox.close();
  }

  removeFile() {
    this.product.Filename = this.mainImagePath || '';
    this.fileType = '';
    this.fileToUpload = null;
    this.product.Base64 = '';
    this.clearMainImageRequested = false;
    this.notShow = true;
  }

  async clearMainImage() {
    if (!this.editMode || !this.mainImagePath || this.clearMainImageRequested) return;
    const confirm = await this.utilService.sweetAlert({ message: 'تصویر اصلی این محصول از نمایش حذف شود؟' });
    if (!confirm || !confirm.value) return;

    this.clearMainImageRequested = true;
    this.product.Filename = '';
    this.product.Base64 = '';
    this.fileToUpload = null;
    this.fileType = '';
    this.notShow = true;
    this.changeDetectorRef.markForCheck();
  }

  restoreMainImage() {
    this.clearMainImageRequested = false;
    this.product.Filename = this.mainImagePath || '';
    this.product.Base64 = '';
    this.fileToUpload = null;
    this.notShow = true;
  }

  async handleFileInput() {
    const inputElement = document.getElementById('files') as HTMLInputElement;
    const file = inputElement?.files?.[0];
    if (!file) return;

    const extension = file.name.split('.').pop()?.toLowerCase() || '';
    if (!ValidFormat.includes(extension)) {
      this.utilService.showNotify('فرمت تصویر باید JPG، PNG، WEBP یا ICO باشد.', 'error');
      inputElement.value = '';
      return;
    }
    if (file.size > MaxImageFileBytes) {
      this.utilService.showNotify('حجم تصویر نباید بیشتر از ۱۰ مگابایت باشد.', 'error');
      inputElement.value = '';
      return;
    }

    this.processingMainImage = true;
    try {
      const optimized = await this.imageOptimization.optimize(file, { maxDimension: 1600, quality: 0.88 });
      this.fileToUpload = optimized.file;
      this.pendingMainResponsiveVariants = await this.imageOptimization.createResponsiveVariants(optimized.file, [320, 480, 640, 960, 1280, 1600]);
      const data = optimized.dataUrl;
      const encoded = data.split(',')[1];
      if (!encoded) throw new Error('Invalid image data');

      this.fileToUpload.base64 = encoded;
      this.fileToUpload.Name = encoded;
      this.product.Filename = optimized.file.name;
      this.product.Base64 = encoded;
      this.clearMainImageRequested = false;
      this.fileType = optimized.file.type;
      this.notShow = true;
    } catch {
      this.fileToUpload = null;
      this.product.Base64 = '';
      this.utilService.showNotify('خواندن تصویر ناموفق بود. لطفاً دوباره انتخاب کنید.', 'error');
    } finally {
      this.processingMainImage = false;
      this.changeDetectorRef.markForCheck();
    }
  }

  async getCategoriess() {
    try {
      const data: any = await this.mainService.getCategories().toPromise();
      this.categoryHomeList = Array.isArray(data?.data) ? data.data : [];
      this.categoryHomeList.forEach((element: any) => {
        element.id = element.categoryId;
        element.text = element.categoryTitle;
      });
      this.changeDetectorRef.markForCheck();
    } catch {
      this.categoryHomeList = [];
      this.utilService.showNotify('خطا در دریافت دسته‌بندی‌ها', 'error');
      this.changeDetectorRef.markForCheck();
    }
  }

  async loadCustomCollections(): Promise<void> {
    try { const r: any = await this.mainService.getAdminCustomCollections().toPromise(); this.customCollections = Array.isArray(r?.data) ? r.data : []; this.changeDetectorRef.markForCheck(); }
    catch { this.customCollections = []; }
  }
  toggleCustomCollection(id: number, checked: boolean): void {
    this.selectedCustomCollectionIds = checked ? [...new Set([...this.selectedCustomCollectionIds, id])] : this.selectedCustomCollectionIds.filter(x => x !== id);
  }
  isCustomCollectionSelected(id: number): boolean { return this.selectedCustomCollectionIds.includes(Number(id)); }

  // async getHomeCategory() {
  //   let data = await this.mainService.getHomeCategory().toPromise();
  //   this.categoryHomeList = data['data'];
  //   this.categoryHomeList.forEach((element: { id: any; fldPkCategory: any; text: any; fldCategoryTitle: any; }) => {
  //     element.id = element.fldPkCategory;
  //     element.text = element.fldCategoryTitle;
  //   });
  // }

  // async getProductCategory() {
  //   let data = await this.mainService.getProductCategory().toPromise();
  //   this.productCategoryList = data['data'];
  //   this.productCategoryList.forEach((element: { id: any; fldPkCategory: any; text: any; fldCategoryTitle: any; }) => {
  //     element.id = element.fldPkCategory;
  //     element.text = element.fldCategoryTitle;
  //   });
  // }

  async saveProduct() {
    if (this.submit || this.processingMainImage) return;
    this.submit = true;
    if (!this.product.title || !this.product.description || this.product.categorySelected == null) {
      this.utilService.showNotify('لطفا همه فیلد هارو پر کنید ', "error");
      this.submit = false;
      return;
    }

    // Send a file name with extension for new uploads; for existing saved images no upload is sent.
    const hasNewMainImage = !!this.product.Base64;
    const imageName = hasNewMainImage ? (this.fileToUpload?.name || this.product.Filename) : null;

    let model = {
      editOrNewId: this.product.productId,
      productName: this.product.title,
      productDescription: this.product.description,
      price: this.product.price,
      count: this.product.count,
      isActive: this.product.isActive ? 1 : 0,
      image: hasNewMainImage ? this.product.Base64 : null,
      imageName: imageName,
      removeMainImage: this.clearMainImageRequested && !hasNewMainImage,
      // categoryId: this.product.categorySelected ? this.product.categorySelected.join(',') : '',
      categoryId: this.product.categorySelected,
      extraDetails: this.product.extraDetail,
      imageFolderPath: "",

    }
    try {
      let data: any = await this.mainService.saveProduct(model).toPromise();
      if (data && (data['data'] > 0 || data['code'] == 200)) {
        const savedProductId = this.product.productId > 0 ? Number(this.product.productId) : Number(data['data']);
        if (savedProductId > 0) await this.mainService.setProductCustomCollections(savedProductId, this.selectedCustomCollectionIds).toPromise();
        if (hasNewMainImage && this.pendingMainResponsiveVariants.length && savedProductId > 0) {
          try {
            const savedInfo: any = await this.mainService.getProductForAdmin(savedProductId).toPromise();
            const imagePath = savedInfo?.data?.[0]?.imageFolderPath;
            if (imagePath) await this.mainService.saveResponsiveVariants(imagePath, this.pendingMainResponsiveVariants).toPromise();
          } catch {
            this.utilService.showNotify('محصول ذخیره شد؛ تولید نسخه‌های کوچک تصویر به بعد موکول شد.', 'warning');
          }
        }
        this.utilService.showNotify("با موفقیت ذخیره شد", "success");
        this.router.navigate(['/admin/product-list']);
      }
      else {
        this.utilService.showNotify(data?.['message'] || 'خطا', "error");
        this.submit = false;
      }
    } catch (error: any) {
      this.utilService.showNotify(error?.error?.message || 'خطا', "error");
      this.submit = false;
    }
  }

  // The price of the product is shown with thousand separators and it is saved as a clean number.
  get priceDisplay(): string {
    const value = this.product.price;
    if (value === null || value === undefined || value === '') {
      return '';
    }
    const digits = String(value).replace(/[^\d]/g, '');
    if (!digits) {
      return '';
    }
    return digits.replace(/\B(?=(\d{3})+(?!\d))/g, ',');
  }

  onPriceChange(value: any) {
    const digits = String(value ?? '').replace(/[^\d]/g, '');
    this.product.price = digits ? Number(digits) : null;
  }

  async getProduct(productId = this.product.productId, requestId = this.productLoadRequestId) {
    try {
      const data: any = await this.mainService.getProductForAdmin(productId).toPromise();
      if (requestId !== this.productLoadRequestId || productId !== this.product.productId) return;
      const info = data && Array.isArray(data['data']) ? data['data'][0] : null;
      if (!info) {
        this.utilService.showNotify('محصول موردنظر پیدا نشد', 'warning');
        this.router.navigate(['/admin/product-list']);
        return;
      }
      this.editMode = true;
      this.product.title = info['productName'];
      this.product.price = info['price'];
      this.product.count = info['count'];
      this.product.categorySelected = info['categoryId'];
      this.product.isActive = info['isActive'];
      this.product.description = info['productDescription'];
      this.product.extraDetail = info['extraDetails'];
      try {
        const memberships: any = await this.mainService.getProductCustomCollections(productId).toPromise();
        if (requestId === this.productLoadRequestId) this.selectedCustomCollectionIds = Array.isArray(memberships?.data) ? memberships.data.map(Number) : [];
      } catch { this.utilService.showNotify('دریافت مجموعه‌های محصول ناموفق بود.', 'warning'); }
      this.mainImagePath = info['imageFolderPath'] || '';
      this.clearMainImageRequested = false;
      this.product.Filename = this.mainImagePath;
      this.product.Base64 = '';
      this.notShow = true;
      this.changeDetectorRef.markForCheck();
    } catch {
      if (requestId === this.productLoadRequestId && productId === this.product.productId) {
        this.utilService.showNotify('خطا در دریافت اطلاعات محصول', 'error');
      }
    }
  }

  async getProductImage(productId = this.product.productId, requestId = this.productLoadRequestId) {
    try {
      const data: any = await this.mainService.getProductGallery(productId).toPromise();
      if (requestId !== this.productLoadRequestId || productId !== this.product.productId) return;
      const paths: string[] = Array.isArray(data?.data) ? data.data : [];
      const pending = (this.productGallery || []).filter((item: any) => !item.isServer);
      const serverItems = paths.map((path: string) => ({
        name: path.split('/').pop() || path,
        path,
        src: this.serverAddress + path,
        isServer: true,
        isVideo: /\.(mp4|m4v|m3u8)$/i.test(path),
        isMain: !!this.mainImagePath && this.mainImagePath === path
      }));
      this.productGallery = [...serverItems, ...pending];
      this.changeDetectorRef.markForCheck();
    } catch {
      if (requestId === this.productLoadRequestId && productId === this.product.productId) {
        this.utilService.showNotify('خطا در دریافت گالری تصاویر', 'error');
      }
    }
  }

  async saveProductImage() {
    if (this.savingGallery) return;
    if (this.pendingGalleryConversions > 0) {
      this.utilService.showNotify('لطفاً تا پایان آماده‌سازی تصاویر صبر کنید.', 'warning');
      return;
    }
    if (this.customGalleryModel.length == 0) {
      this.utilService.showNotify('لطفا عکس مورد نظر را انتخاب کنید', 'error');
      return
    }
    this.savingGallery = true;
    const uploadedGalleryItems = [...this.customGalleryModel];
    let imageList: any = []
    uploadedGalleryItems.forEach((element: any) => {
      imageList.push({ imageName: element.name, image: element.base64 });
    });

    let model = {
      productId: this.product.productId,
      imageList: imageList
    }
    try {
      let res: any = await this.mainService.saveProductGallery(model).toPromise();
      if (res && (res['data'] == 1 || res['code'] == 200)) {
        this.customGalleryModel = [];
        await this.getProduct();
        await this.getProductImage();
        const savedGalleryItems = (this.productGallery || []).filter((item: any) => item.isServer).slice(-uploadedGalleryItems.length);
        for (let index = 0; index < Math.min(savedGalleryItems.length, uploadedGalleryItems.length); index++) {
          const variants = uploadedGalleryItems[index]?.responsiveVariants || [];
          if (savedGalleryItems[index]?.path && variants.length) {
            try { await this.mainService.saveResponsiveVariants(savedGalleryItems[index].path, variants).toPromise(); }
            catch { this.utilService.showNotify('تصویر گالری ذخیره شد؛ تولید نسخه کوچک آن به بعد موکول شد.', 'warning'); }
          }
        }
        this.utilService.showNotify('گالری با موفقیت ذخیره شد', 'success')
      } else {
        this.utilService.showNotify(res?.['message'] || 'خطا در ذخیره گالری', 'error')
      }
    } catch (error: any) {
      this.utilService.showNotify(error?.error?.message || 'خطا در ذخیره گالری', 'error')
    } finally {
      this.savingGallery = false;
      this.changeDetectorRef.markForCheck();
    }
  }

  onSelect(event: { addedFiles: File[]; }) {
    const remainingSlots = MaxGalleryImagesPerBatch - this.customGalleryModel.length;
    if (remainingSlots <= 0) {
      this.utilService.showNotify('در هر نوبت حداکثر ۲۰ تصویر قابل ذخیره است.', 'warning');
      return;
    }

    const selectedFiles = event.addedFiles.slice(0, remainingSlots);
    if (selectedFiles.length < event.addedFiles.length) {
      this.utilService.showNotify('در هر نوبت حداکثر ۲۰ تصویر قابل ذخیره است؛ فایل‌های اضافه انتخاب نشدند.', 'warning');
    }

    const requestId = this.productLoadRequestId;
    selectedFiles.forEach(async (file: File) => {
      const extension = file.name.split('.').pop()?.toLowerCase() || '';
      if (!ValidFormat.includes(extension)) {
        this.utilService.showNotify('فرمت تصویر باید JPG، PNG، WEBP یا ICO باشد.', 'error');
        return;
      }
      if (file.size > MaxImageFileBytes) {
        this.utilService.showNotify('حجم هر تصویر نباید بیشتر از ۱۰ مگابایت باشد.', 'error');
        return;
      }

      const photoModel: any = { name: file.name, isServer: false };
      this.productGallery.push(photoModel);
      this.customGalleryModel.push(photoModel);
      this.pendingGalleryConversions++;
      this.changeDetectorRef.markForCheck();

      try {
        const optimized = await this.imageOptimization.optimize(file, { maxDimension: 1200, quality: 0.88 });
        photoModel.responsiveVariants = await this.imageOptimization.createResponsiveVariants(optimized.file, [160, 240, 320, 480, 640, 960]);
        const encoded = optimized.dataUrl.split(',')[1];
        if (!encoded) throw new Error('Invalid image data');
        if (requestId !== this.productLoadRequestId) return;
        photoModel.name = optimized.file.name;
        photoModel.base64 = encoded;
        photoModel.src = optimized.dataUrl;
        photoModel.isVideo = false;
      } catch {
        this.productGallery = this.productGallery.filter((item: any) => item !== photoModel);
        this.customGalleryModel = this.customGalleryModel.filter((item: any) => item !== photoModel);
        this.utilService.showNotify('خواندن یکی از تصاویر ناموفق بود.', 'error');
      } finally {
        if (requestId === this.productLoadRequestId) {
          this.pendingGalleryConversions = Math.max(0, this.pendingGalleryConversions - 1);
          this.changeDetectorRef.markForCheck();
        }
      }
    });
  }

  removePendingGalleryImage(elem: any) {
    this.productGallery = (this.productGallery || []).filter((item: any) => item !== elem);
    this.customGalleryModel = (this.customGalleryModel || []).filter((item: any) => item !== elem);
  }

  async setAsMain(elem: any) {
    if (!elem?.isServer || !elem.path) {
      return;
    }
    try {
      const res: any = await this.mainService.setMainGalleryImage(this.product.productId, elem.path).toPromise();
      if (res && (res['data'] == 1 || res['code'] == 200)) {
        this.mainImagePath = elem.path;
        this.product.Filename = this.mainImagePath;
        this.product.Base64 = '';
        this.notShow = true;
        await this.getProduct();
        await this.getProductImage();
        this.utilService.showNotify('عکس اصلی محصول تنظیم شد', 'success');
      } else {
        this.utilService.showNotify(res?.['message'] || 'خطا در تنظیم عکس اصلی', 'error');
      }
    } catch (error: any) {
      this.utilService.showNotify(error?.error?.message || 'خطا در تنظیم عکس اصلی', 'error');
    }
  }

  async deleteGalleryImage(elem: any) {
    if (!elem?.isServer || !elem.path) {
      return;
    }
    const confirm = await this.utilService.sweetAlert({ message: 'از حذف این عکس مطمئن هستید؟' });
    if (!confirm || !confirm.value) {
      return;
    }
    try {
      const res: any = await this.mainService.deleteProductGalleryImage(this.product.productId, elem.path).toPromise();
      if (res && (res['data'] == 1 || res['code'] == 200)) {
        await this.getProduct();
        await this.getProductImage();
        this.utilService.showNotify('عکس حذف شد', 'success');
      } else {
        this.utilService.showNotify(res?.['message'] || 'خطا در حذف عکس', 'error');
      }
    } catch (error: any) {
      this.utilService.showNotify(error?.error?.message || 'خطا در حذف عکس', 'error');
    }
  }

  showPhotoGalleryModal() {
    this.isShowPhotoGalleryModal = true;
  }

}
