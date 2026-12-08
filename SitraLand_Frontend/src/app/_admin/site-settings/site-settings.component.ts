import { ChangeDetectionStrategy, ChangeDetectorRef, Component, OnInit } from '@angular/core';
import { environment } from 'src/environments/environment';
import { MainService } from 'src/app/services/main.service';
import { SiteBrandingService } from 'src/app/services/site-branding.service';
import { UtilService } from 'src/app/services/util.service';
import { ImageOptimizationService } from 'src/app/services/image-optimization.service';

@Component({
  standalone: false,
  selector: 'app-site-settings',
  templateUrl: './site-settings.component.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrls: ['./site-settings.component.css']
})
export class SiteSettingsComponent implements OnInit {
  settings: any = {};
  categories: any[] = [];
  loading = true;
  loadError = false;
  savingKey: string | null = null;
  migrationInventory: any = null;
  migrationLoading = false;
  migrationRunning = false;
  migrationPauseRequested = false;
  migrationProgress = { total: 0, processed: 0, converted: 0, noSavings: 0, failed: 0, missing: 0, skipped: 0 };
  migrationErrors: any[] = [];
  responsiveMigrationRunning = false;
  responsiveMigrationPauseRequested = false;
  responsiveProgress = { total: 0, processed: 0, variants: 0, skipped: 0, failed: 0 };
  responsiveErrors: any[] = [];
  responsiveInventorySummary = { completed: 0, pending: 0, totalVariants: 0 };
  server = environment.url + '/images/';

  // Selected files/base64 previews per key/category
  selected: { [key: string]: { fileName: string; base64: string; preview?: string; responsiveVariants?: Array<{ width: number; imageBase64: string }> } } = {};

  brandingItems = [
    { key: 'navbarLogo', label: 'لوگوی نوار بالا (Navbar)', hint: 'لوگوی نمایش‌داده‌شده در هدر سایت' },
    { key: 'siteLogo', label: 'لوگوی اصلی سایت (ورود/ثبت‌نام)', hint: 'لوگوی اصلی که در صفحات ورود و ثبت‌نام نمایش داده می‌شود' },
    { key: 'heroBanner', label: 'بنر/تصویر اصلی صفحه خانه', hint: 'تصویر بزرگ بخش بالای صفحه اصلی' }
  ];

  constructor(
    private mainService: MainService,
    private brandingService: SiteBrandingService,
    private utilService: UtilService,
    private cdr: ChangeDetectorRef,
    private imageOptimization: ImageOptimizationService
  ) { }

  async ngOnInit() {
    await this.loadAll();
  }

  async loadAll() {
    this.loading = true;
    this.loadError = false;
    this.cdr.markForCheck();
    try {
      await this.brandingService.refresh();
      this.settings = { ...(this.brandingService.settings || {}) };
      const catRes: any = await this.mainService.getCategories().toPromise();
      this.categories = (catRes && catRes['data']) ? catRes['data'] : [];
    } catch {
      this.loadError = true;
      this.utilService.showNotify('خطا در دریافت تنظیمات', 'error');
    } finally {
      this.loading = false;
      this.cdr.markForCheck();
    }
  }

  retryLoadAll(): void { this.loadAll(); }

  settingImageUrl(key: string): string {
    if (this.selected[key]?.preview) return this.selected[key].preview as string;
    const val = this.settings[key];
    return this.brandingService.imageUrl(val, '');
  }

  categoryImageUrl(cat: any): string {
    const sel = this.selected['cat_' + cat.categoryId];
    if (sel?.preview) return sel.preview as string;
    if (cat.imagePath) return this.server + cat.imagePath;
    return '';
  }

  async onFileChange(event: any, key: string) {
    const file = event?.target?.files?.[0];
    if (!file) return;

    const allowedExtensions = ['jpg', 'jpeg', 'png', 'webp', 'ico'];
    const extension = file.name.split('.').pop()?.toLowerCase() || '';
    if (!allowedExtensions.includes(extension)) {
      event.target.value = '';
      this.utilService.showNotify('فرمت تصویر باید JPG، PNG، WEBP یا ICO باشد.', 'error');
      return;
    }
    if (file.size > 10 * 1024 * 1024) {
      event.target.value = '';
      this.utilService.showNotify('حجم تصویر نباید بیشتر از ۱۰ مگابایت باشد.', 'error');
      return;
    }

    try {
      const optimized = await this.imageOptimization.optimize(file, {
        maxDimension: key === 'heroBanner' ? 1920 : 1200,
        quality: 0.9
      });
      const parts = optimized.dataUrl.split(',');
      const responsiveVariants = await this.imageOptimization.createResponsiveVariants(optimized.file, key === 'heroBanner' ? [320, 480, 640, 960, 1280, 1600] : [160, 240, 320, 480, 640, 960]);
      this.selected[key] = {
        fileName: optimized.file.name,
        base64: parts.length > 1 ? parts[1] : optimized.dataUrl,
        preview: optimized.dataUrl,
        responsiveVariants
      };
      this.cdr.markForCheck();
    } catch {
      this.utilService.showNotify('خطا در خواندن فایل', 'error');
    }
  }

  async saveBranding(key: string) {
    const sel = this.selected[key];
    if (!sel) {
      this.utilService.showNotify('ابتدا یک تصویر انتخاب کنید', 'error');
      return;
    }
    this.savingKey = key;
    this.cdr.markForCheck();
    try {
      const res: any = await this.mainService.saveSiteSetting({
        key,
        image: sel.base64,
        imageName: sel.fileName
      }).toPromise();
      if (res && (res['code'] == 200 || res['message'] == 'Success')) {
        this.utilService.showNotify('با موفقیت ذخیره شد', 'success');
        delete this.selected[key];
        await this.loadAll();
        const savedPath = this.settings[key];
        if (savedPath && sel.responsiveVariants?.length) {
          try { await this.mainService.saveResponsiveVariants(savedPath, sel.responsiveVariants).toPromise(); }
          catch { this.utilService.showNotify('تصویر ذخیره شد؛ تولید نسخه‌های کوچک آن به بعد موکول شد.', 'warning'); }
        }
      } else {
        this.utilService.showNotify(res?.['message'] || 'خطا در ذخیره', 'error');
      }
    } catch (e: any) {
      this.utilService.showNotify(e?.error?.message || 'خطا در ذخیره', 'error');
    } finally {
      this.savingKey = null;
      this.cdr.markForCheck();
    }
  }

  async clearBranding(key: string) {
    const confirm = await this.utilService.sweetAlert({ message: 'تصویر فعلی حذف و به حالت پیش‌فرض برگردد؟' });
    if (!confirm || !confirm.value) return;
    this.savingKey = key;
    this.cdr.markForCheck();
    try {
      const res: any = await this.mainService.saveSiteSetting({ key, value: null }).toPromise();
      if (res && (res['code'] == 200 || res['message'] == 'Success')) {
        this.utilService.showNotify('به حالت پیش‌فرض بازگشت', 'success');
        delete this.selected[key];
        await this.loadAll();
      } else {
        this.utilService.showNotify(res?.['message'] || 'خطا', 'error');
      }
    } catch (e: any) {
      this.utilService.showNotify(e?.error?.message || 'خطا', 'error');
    } finally {
      this.savingKey = null;
      this.cdr.markForCheck();
    }
  }


  async loadImageMigrationInventory(): Promise<void> {
    this.migrationLoading = true;
    this.cdr.markForCheck();
    try {
      this.migrationInventory = await this.mainService.getImageMigrationInventory().toPromise();
      this.updateResponsiveInventorySummary();
    } catch (e: any) {
      this.utilService.showNotify(e?.error?.message || 'دریافت فهرست تصاویر ناموفق بود', 'error');
    } finally {
      this.migrationLoading = false;
      this.cdr.markForCheck();
    }
  }

  async startImageMigration(): Promise<void> {
    if (this.migrationRunning) return;
    if (!this.migrationInventory) await this.loadImageMigrationInventory();
    const files: any[] = this.migrationInventory?.files || [];
    if (!files.length) {
      this.utilService.showNotify('تصویر قابل مهاجرتی پیدا نشد.', 'success');
      return;
    }

    const confirmation = await this.utilService.sweetAlert({
      message: 'نسخه WebP در کنار فایل اصلی ساخته می‌شود. فایل اصلی حذف نمی‌شود و فقط پس از اعتبارسنجی، ارجاع تصاویر فعلی سایت تغییر می‌کند. تصاویر سفارش‌های قبلی دست‌نخورده می‌مانند. ادامه می‌دهید؟'
    });
    if (!confirmation || !confirmation.value) return;

    this.migrationRunning = true;
    this.migrationPauseRequested = false;
    this.migrationErrors = [];
    this.migrationProgress = {
      total: files.length, processed: 0, converted: 0, noSavings: 0, failed: 0, missing: 0, skipped: 0
    };
    this.cdr.markForCheck();

    try {
      for (const item of files) {
        if (this.migrationPauseRequested) break;
        try {
          const imageBlob: Blob = await this.mainService.getImageForMigration(item.path).toPromise();
          const fileName = item.path.split('/').pop() || 'legacy-image.jpg';
          const extension = fileName.split('.').pop()?.toLowerCase();
          const mimeType = imageBlob.type || (extension === 'png' ? 'image/png' : 'image/jpeg');
          const sourceFile = new File([imageBlob], fileName, { type: mimeType });
          const optimized = await this.imageOptimization.optimize(sourceFile, {
            maxDimension: 1600,
            quality: 0.86
          });

          if (!optimized.optimized || optimized.file.type !== 'image/webp') {
            this.migrationProgress.noSavings++;
          } else {
            const parts = optimized.dataUrl.split(',');
            const base64 = parts.length > 1 ? parts[1] : '';
            const result: any = await this.mainService.migrateImageToWebp(item.path, base64).toPromise();
            if (result?.status === 'converted') this.migrationProgress.converted++;
            else if (result?.status === 'no-savings') this.migrationProgress.noSavings++;
            else if (result?.status === 'missing') this.migrationProgress.missing++;
            else if (result?.status === 'failed') {
              this.migrationProgress.failed++;
              this.migrationErrors.push(result);
            } else this.migrationProgress.skipped++;
          }
        } catch (e: any) {
          this.migrationProgress.failed++;
          this.migrationErrors.push({ path: item.path, message: e?.error?.message || e?.message || 'خطای پردازش تصویر' });
        } finally {
          this.migrationProgress.processed++;
          this.cdr.markForCheck();
        }
      }
    } finally {
      this.migrationRunning = false;
      await this.loadImageMigrationInventory();
      this.cdr.markForCheck();
    }

    if (this.migrationPauseRequested) {
      this.utilService.showNotify('عملیات متوقف شد؛ با شروع مجدد، تصاویر باقی‌مانده بررسی می‌شوند.', 'info');
    } else {
      this.utilService.showNotify('پردازش فهرست تصاویر به پایان رسید.', 'success');
    }
  }

  private updateResponsiveInventorySummary(): void {
    const files: any[] = this.migrationInventory?.files || [];
    this.responsiveInventorySummary = {
      completed: files.filter(item => Number(item.responsiveVariantCount) > 0).length,
      pending: files.filter(item => Number(item.responsiveVariantCount) === 0).length,
      totalVariants: files.reduce((sum, item) => sum + (Number(item.responsiveVariantCount) || 0), 0)
    };
  }

  async generateResponsiveVariants(): Promise<void> {
    if (this.responsiveMigrationRunning) return;
    if (!this.migrationInventory) await this.loadImageMigrationInventory();
    this.updateResponsiveInventorySummary();
    const files: any[] = (this.migrationInventory?.files || [])
      .filter((item: any) => Number(item.responsiveVariantCount) === 0);
    if (!files.length) {
      this.utilService.showNotify('برای همه تصاویر نسخه واکنش‌گرا موجود است؛ مورد باقی‌مانده‌ای وجود ندارد.', 'success');
      return;
    }

    const confirmation = await this.utilService.sweetAlert({
      message: 'نسخه‌های WebP کوچک‌تر برای نمایش موبایل و دسکتاپ در پوشه جداگانه ساخته می‌شوند. تصاویر اصلی و تصاویر سفارش‌های تاریخی حذف یا بازنویسی نمی‌شوند. ادامه می‌دهید؟'
    });
    if (!confirmation || !confirmation.value) return;

    this.responsiveMigrationRunning = true;
    this.responsiveMigrationPauseRequested = false;
    this.responsiveErrors = [];
    this.responsiveProgress = { total: files.length, processed: 0, variants: 0, skipped: 0, failed: 0 };
    this.cdr.markForCheck();

    try {
      for (const item of files) {
        if (this.responsiveMigrationPauseRequested) break;
        try {
          const imageBlob: Blob = await this.mainService.getImageForMigration(item.path).toPromise();
          const fileName = item.path.split('/').pop() || 'image.webp';
          const sourceFile = new File([imageBlob], fileName, {
            type: imageBlob.type || 'image/webp'
          });
          const variants = await this.imageOptimization.createResponsiveVariants(
            sourceFile, [160, 240, 320, 480, 640, 800, 960, 1280, 1600]
          );

          if (!variants.length) {
            this.responsiveProgress.skipped++;
          } else {
            const result: any = await this.mainService.saveResponsiveVariants(item.path, variants).toPromise();
            const saved = Number(result?.saved) || 0;
            this.responsiveProgress.variants += saved;
            if (!saved) this.responsiveProgress.skipped++;
          }
        } catch (e: any) {
          this.responsiveProgress.failed++;
          this.responsiveErrors.push({
            path: item.path,
            message: e?.error?.message || e?.message || 'خطای تولید نسخه‌های واکنش‌گرا'
          });
        } finally {
          this.responsiveProgress.processed++;
          this.cdr.markForCheck();
        }
      }
    } finally {
      this.responsiveMigrationRunning = false;
      this.cdr.markForCheck();
    }

    this.utilService.showNotify(
      this.responsiveMigrationPauseRequested
        ? 'تولید نسخه‌ها متوقف شد؛ می‌توانید دوباره اجرا کنید.'
        : 'بررسی و تولید نسخه‌های واکنش‌گرا به پایان رسید.',
      this.responsiveProgress.failed ? 'warning' : 'success'
    );
  }

  pauseResponsiveMigration(): void {
    this.responsiveMigrationPauseRequested = true;
  }

  pauseImageMigration(): void {
    this.migrationPauseRequested = true;
  }

  formatMigrationBytes(value: number): string {
    if (!value) return '۰ بایت';
    const units = ['بایت', 'کیلوبایت', 'مگابایت', 'گیگابایت'];
    let size = value;
    let unit = 0;
    while (size >= 1024 && unit < units.length - 1) { size /= 1024; unit++; }
    return size.toFixed(unit === 0 ? 0 : 1) + ' ' + units[unit];
  }

  async saveCategoryImage(cat: any) {
    const key = 'cat_' + cat.categoryId;
    const sel = this.selected[key];
    if (!sel) {
      this.utilService.showNotify('ابتدا یک تصویر برای این دسته‌بندی انتخاب کنید', 'error');
      return;
    }
    this.savingKey = key;
    this.cdr.markForCheck();
    try {
      const res: any = await this.mainService.saveCategory({
        editOrNewId: cat.categoryId,
        categoryTitle: cat.categoryTitle,
        image: sel.base64,
        imageName: sel.fileName
      }).toPromise();
      if (res && (res['code'] == 200 || res['message'] == 'Success' || res['message'] == 'Updated' || res['data'] == 1)) {
        this.utilService.showNotify('تصویر دسته‌بندی ذخیره شد', 'success');
        delete this.selected[key];
        await this.loadAll();
        const savedCategory = this.categories.find((item: any) => Number(item.categoryId) === Number(cat.categoryId));
        if (savedCategory?.imagePath && sel.responsiveVariants?.length) {
          try { await this.mainService.saveResponsiveVariants(savedCategory.imagePath, sel.responsiveVariants).toPromise(); }
          catch { this.utilService.showNotify('دسته‌بندی ذخیره شد؛ تولید نسخه‌های کوچک تصویر به بعد موکول شد.', 'warning'); }
        }
      } else {
        this.utilService.showNotify(res?.['message'] || 'خطا در ذخیره', 'error');
      }
    } catch (e: any) {
      this.utilService.showNotify(e?.error?.message || 'خطا در ذخیره', 'error');
    } finally {
      this.savingKey = null;
      this.cdr.markForCheck();
    }
  }
}
