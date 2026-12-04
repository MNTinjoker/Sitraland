import { ComponentFixture, TestBed } from '@angular/core/testing';
import { CheckoutShopComponent } from './checkout-shop.component';
import { CheckoutShopModule } from './checkout-shop.module';
import { configureTestBed } from 'src/testing/test-helpers';

describe('CheckoutShopComponent', () => {
  let component: CheckoutShopComponent;
  let fixture: ComponentFixture<CheckoutShopComponent>;
  let notifySpy: jasmine.Spy;

  beforeEach(async () => {
    configureTestBed(CheckoutShopComponent, CheckoutShopModule);
    await TestBed.compileComponents();
  });

  beforeEach(() => {
    fixture = TestBed.createComponent(CheckoutShopComponent);
    component = fixture.componentInstance;
    notifySpy = spyOn((component as any).utilService, 'showNotify');
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('validates Iranian national-code checksum', () => {
    expect(component.isValidIranianNationalCode('1234567890')).toBe(true);
    expect(component.isValidIranianNationalCode('1111111111')).toBe(false);
    expect(component.isValidIranianNationalCode('123456789')).toBe(false);
    expect(component.isValidIranianNationalCode('123456789a')).toBe(false);
  });

  it('does not confirm an address when required customer details are missing', () => {
    component.userInfo = {};

    component.confirmAddressModal();

    expect(component.showConfirmAddress).toBe(false);
    expect(component.validationErrors.name).toBe('نام را وارد کنید.');
    expect(component.validationErrors.mobile).toBe('شماره همراه را وارد کنید.');
    expect(component.validationErrors.nationalCode).toBe('کد ملی را وارد کنید.');
    expect(component.validationErrors.State).toBe('استان را وارد کنید.');
    expect(component.validationErrors.address).toBe('نشانی تحویل را وارد کنید.');
    expect(notifySpy).toHaveBeenCalledWith('نام را وارد کنید.', 'error');
  });

  it('rejects invalid mobile numbers and national codes', () => {
    component.userInfo = {
      name: 'علی',
      lastName: 'رضایی',
      mobile: '0912345',
      nationalCode: '1111111111',
      State: 'تهران',
      address: 'خیابان نمونه'
    };

    component.confirmAddressModal();

    expect(component.showConfirmAddress).toBe(false);
    expect(component.validationErrors.mobile).toBe('شماره همراه باید با ۰۹ شروع شود و ۱۱ رقم باشد.');
    expect(component.validationErrors.nationalCode).toBe('کد ملی معتبر نیست؛ لطفاً کد ملی ۱۰ رقمی صحیح وارد کنید.');
  });

  it('trims valid customer details and opens address confirmation', () => {
    component.userInfo = {
      name: '  علی  ',
      lastName: ' رضایی ',
      mobile: ' 09123456789 ',
      nationalCode: '1234567890',
      State: ' تهران ',
      address: ' خیابان نمونه، پلاک ۱ '
    };

    component.confirmAddressModal();

    expect(component.showConfirmAddress).toBe(true);
    expect(component.userInfo.name).toBe('علی');
    expect(component.userInfo.lastName).toBe('رضایی');
    expect(component.userInfo.mobile).toBe('09123456789');
    expect(component.userInfo.State).toBe('تهران');
    expect(component.userInfo.address).toBe('خیابان نمونه، پلاک ۱');
    expect(component.receiverName).toBe('علی رضایی');
    expect(component.validationErrors).toEqual({});
    expect(notifySpy).not.toHaveBeenCalled();
  });
});
