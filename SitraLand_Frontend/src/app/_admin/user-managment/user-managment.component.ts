import { Router } from '@angular/router';
import { ChangeDetectorRef, Component, OnInit, OnDestroy, ChangeDetectionStrategy } from '@angular/core';
import { MainService } from 'src/app/services/main.service';
import { UtilService } from 'src/app/services/util.service';

@Component({
  standalone: false,
  selector: 'app-user-managment',
  templateUrl: './user-managment.component.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrls: ['./user-managment.component.css']
})
export class UserManagmentComponent implements OnInit, OnDestroy {
  roles = [];
  users: any[] = [];
  selectedId = -1;
  submit = false;
  showPreLoader = false;
  usersLoadError = false;
  rolesLoadError = false;
  editMode = false;
  model: any = {};
  newPassword = '';
  confirmPassword = '';
  resettingPassword = false;
  currentRole = '';
  private usersRequestId = 0;

  constructor(
    private changeDetectorRef: ChangeDetectorRef,
    private mainService: MainService,
    private utilService: UtilService,
    private router: Router
  ) { }

  async ngOnInit() {
    await this.loadRoles();
    // Load a useful default view instead of showing an unexplained empty table.
    await this.getUsers('admin');
  }

  async loadRoles(): Promise<void> {
    this.rolesLoadError = false;
    try {
      const roles: any = await this.mainService.getRoles().toPromise();
      this.roles = Array.isArray(roles?.data) ? roles.data : [];
      if (!this.roles.length) this.rolesLoadError = true;
    } catch {
      this.rolesLoadError = true;
      this.utilService.showNotify('خطا در دریافت نقش‌های کاربران', 'error');
    }
    this.changeDetectorRef.markForCheck();
  }

  ngOnDestroy() {
    this.usersRequestId++;
  }

  async getUsers(role: string) {
    const requestId = ++this.usersRequestId;
    this.currentRole = role;
    this.showPreLoader = true;
    this.usersLoadError = false;
    this.changeDetectorRef.markForCheck();
    try {
      const response: any = await this.mainService.GetRoleBasedUsers(role).toPromise();
      if (requestId !== this.usersRequestId) return;
      this.users = response?.data || [];
      this.model = {};
      this.editMode = false;
    } catch {
      if (requestId === this.usersRequestId) {
        this.users = [];
        this.usersLoadError = true;
        this.utilService.showNotify('دریافت فهرست کاربران ناموفق بود', 'error');
      }
    } finally {
      if (requestId === this.usersRequestId) {
        this.showPreLoader = false;
        this.changeDetectorRef.markForCheck();
      }
    }
  }

  retryLoadUsers(): void { if (this.currentRole) this.getUsers(this.currentRole); }

  async saveUser() {
    if (this.submit || !this.model.name || !this.model.Role) return;
    if (String(this.model.Role).toLowerCase() === String(this.model.originalRole).toLowerCase()) {
      this.utilService.showNotify('نقش انتخاب‌شده با نقش فعلی یکسان است', 'info');
      return;
    }

    this.submit = true;
    try {
      const confirmation = await this.utilService.sweetAlert({
        title: 'آیا از تغییر سطح دسترسی این کاربر مطمئن هستید؟',
        message: 'این تغییر می‌تواند دسترسی کاربر به بخش‌های مدیریتی را تغییر دهد.'
      });
      if (!confirmation?.value) return;

      const response: any = await this.mainService.addRoleToUser({
        userName: this.model.name,
        role: this.model.Role
      }).toPromise();
      if (response?.code === 200) {
        this.utilService.showNotify('نقش کاربر با موفقیت به‌روزرسانی شد', 'success');
        await this.getUsers(this.model.Role.toLowerCase());
        this.clear();
      } else {
        this.utilService.showNotify(response?.message || 'خطا در به‌روزرسانی نقش', 'error');
      }
    } catch {
      this.utilService.showNotify('خطا در به‌روزرسانی نقش کاربر', 'error');
    } finally {
      this.submit = false;
    }
  }

  async resetUserPassword() {
    if (this.resettingPassword || !this.model.name) return;
    const passwordPolicy = /^(?=.*[a-z])(?=.*[A-Z])(?=.*\\d).{6,100}$/;
    if (!passwordPolicy.test(this.newPassword) || this.newPassword !== this.confirmPassword) {
      this.utilService.showNotify('رمز باید حداقل ۶ کاراکتر و شامل حروف کوچک، حروف بزرگ و عدد باشد؛ تکرار رمز هم باید یکسان باشد.', 'error');
      return;
    }

    // Lock before opening the confirmation dialog to prevent duplicate resets.
    this.resettingPassword = true;
    this.changeDetectorRef.markForCheck();
    try {
      const confirmation = await this.utilService.sweetAlert({
        title: 'آیا از تغییر رمز عبور این کاربر مطمئن هستید؟',
        message: 'رمز قبلی دیگر قابل استفاده نخواهد بود.'
      });
      if (!confirmation?.value) return;

      const response: any = await this.mainService.adminResetPassword({
        userName: this.model.name,
        newPassword: this.newPassword
      }).toPromise();
      if (response?.code === 200) {
        this.utilService.showNotify('رمز عبور کاربر با موفقیت تغییر کرد', 'success');
        this.newPassword = '';
        this.confirmPassword = '';
      } else {
        const details = Array.isArray(response?.data) ? response.data.join('، ') : '';
        this.utilService.showNotify(details || response?.message || 'تغییر رمز عبور ناموفق بود', 'error');
      }
    } catch (error: any) {
      const details = Array.isArray(error?.error?.data) ? error.error.data.join('، ') : '';
      this.utilService.showNotify(details || 'تغییر رمز عبور ناموفق بود', 'error');
    } finally {
      this.resettingPassword = false;
      this.changeDetectorRef.markForCheck();
    }
  }

  clear() {
    this.model = {};
    this.newPassword = '';
    this.confirmPassword = '';
    this.editMode = false;
  }

  selectedUser(user: any) {
    this.model.name = user.userName;
    this.model.fullName = user.fullName || user.userName;
    this.model.phoneNumber = user.phoneNumber;
    this.model.originalRole = this.currentRole;
    this.model.Role = this.roles.find((role: any) => String(role.name).toLowerCase() === String(this.currentRole).toLowerCase())?.name || null;
    this.newPassword = '';
    this.confirmPassword = '';
    this.editMode = true;
  }
}
