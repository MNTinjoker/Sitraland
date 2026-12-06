import { vi } from 'vitest';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Subject, of } from 'rxjs';
import { MainService } from 'src/app/services/main.service';
import { UtilService } from 'src/app/services/util.service';
import { configureTestBed } from 'src/testing/test-helpers';
import { UserManagmentComponent } from './user-managment.component';
import { UserManagmentModule } from './user-managment.module';

describe('UserManagmentComponent', () => {
  let component: UserManagmentComponent;
  let fixture: ComponentFixture<UserManagmentComponent>;
  let mainService: MainService;
  let utilService: UtilService;

  beforeEach(async () => {
    configureTestBed(UserManagmentComponent, UserManagmentModule);
    await TestBed.compileComponents();

    mainService = TestBed.inject(MainService);
    utilService = TestBed.inject(UtilService);
    vi.spyOn(mainService, 'getRoles').mockReturnValue(of({
      data: [{ name: 'User', normalizedName: 'USER' }, { name: 'Admin', normalizedName: 'ADMIN' }]
    }) as any);

    fixture = TestBed.createComponent(UserManagmentComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('keeps the newest user list when role requests finish out of order', async () => {
    const olderResponse = new Subject<any>();
    const newerResponse = new Subject<any>();
    vi.spyOn(mainService, 'GetRoleBasedUsers')
      .mockReturnValueOnce(olderResponse.asObservable() as any)
      .mockReturnValueOnce(newerResponse.asObservable() as any);

    const olderRequest = component.getUsers('admin');
    const newerRequest = component.getUsers('user');

    newerResponse.next({ data: [{ userName: 'new-user' }] });
    newerResponse.complete();
    await newerRequest;

    olderResponse.next({ data: [{ userName: 'old-admin' }] });
    olderResponse.complete();
    await olderRequest;

    expect(component.users[0].userName).toBe('new-user');
    expect(component.currentRole).toBe('user');
    expect(component.showPreLoader).toBe(false);
  });

  it('prevents duplicate password reset confirmations for the selected user', async () => {
    component.model = { name: '09120000000' };
    component.newPassword = 'Strong123';
    component.confirmPassword = 'Strong123';
    let resolveConfirmation: (value: any) => void = () => { };
    const confirmation = new Promise(resolve => { resolveConfirmation = resolve; });
    const sweetAlert = vi.spyOn(utilService, 'sweetAlert').mockReturnValue(confirmation as any);
    const resetPassword = vi.spyOn(mainService, 'adminResetPassword');

    const firstReset = component.resetUserPassword();
    const duplicateReset = component.resetUserPassword();

    expect(sweetAlert).toHaveBeenCalledTimes(1);
    expect(component.resettingPassword).toBe(true);
    resolveConfirmation({ value: false });
    await Promise.all([firstReset, duplicateReset]);

    expect(resetPassword).not.toHaveBeenCalled();
    expect(component.resettingPassword).toBe(false);
  });

  it('requires confirmation before changing a user role', async () => {
    component.model = { name: '09120000000', Role: 'Admin', originalRole: 'User' };
    vi.spyOn(utilService, 'sweetAlert').mockResolvedValue({ value: false } as any);
    const roleChange = vi.spyOn(mainService, 'addRoleToUser');

    await component.saveUser();

    expect(roleChange).not.toHaveBeenCalled();
    expect(component.submit).toBe(false);
  });

  it('does not call the API when the selected role is unchanged', async () => {
    component.model = { name: '09120000000', Role: 'User', originalRole: 'User' };
    const roleChange = vi.spyOn(mainService, 'addRoleToUser');

    await component.saveUser();

    expect(roleChange).not.toHaveBeenCalled();
  });
});
