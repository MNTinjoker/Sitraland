import { Router } from '@angular/router';
import { ChangeDetectorRef, Component, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { MainService } from 'src/app/services/main.service';
import { UtilService } from 'src/app/services/util.service';

@Component({
  standalone: false,
  selector: 'app-user-managment',
  templateUrl: './user-managment.component.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrls: ['./user-managment.component.css']
})
export class UserManagmentComponent implements OnInit {
  roles = [];
  users: any[] = [];
  selectedId = -1;
  submit = false;
  showPreLoader = false;
  editMode = false;
  model: any = {};
  newPassword = '';
  confirmPassword = '';
  resettingPassword = false;

  constructor(
    private changeDetectorRef: ChangeDetectorRef,
    private mainService: MainService,
    private utilService: UtilService,
    private router: Router
  ) { }

  async ngOnInit() {
    try {
      const roles: any = await this.mainService.getRoles().toPromise();
      this.roles = roles?.data || [];
    } catch {
      this.utilService.showNotify('خطا در دریافت اطلاعات', 'error');
    }
  }

  async getUsers(role: string) {
    this.showPreLoader = true;
    try {
      const response: any = await this.mainService.GetRoleBasedUsers(role).toPromise();
      this.users = response?.data || [];
    } catch {
      this.utilService.showNotify('دریافت فهرست کاربران ناموفق بود', 'error');
    } finally {
      this.showPreLoader = false;
      this.changeDetectorRef.detectChanges();
    }
  }

  async saveUser() {
    if (this.submit || !this.model.name || !this.model.Role) return;
    this.submit = true;
    try {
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
    if (this.newPassword.length < 6 || this.newPassword !== this.confirmPassword) {
      this.utilService.showNotify('رمز جدید باید حداقل ۶ کاراکتر باشد و با تکرار آن یکسان باشد', 'error');
      return;
    }
    this.resettingPassword = true;
    try {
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
    this.model.Role = null;
    this.newPassword = '';
    this.confirmPassword = '';
    this.editMode = true;
  }
}
