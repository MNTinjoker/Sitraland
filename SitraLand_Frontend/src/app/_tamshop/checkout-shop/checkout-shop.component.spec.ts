import { ComponentFixture, TestBed } from '@angular/core/testing';
import { CheckoutShopComponent } from './checkout-shop.component';
import { CheckoutShopModule } from './checkout-shop.module';
import { configureTestBed } from 'src/testing/test-helpers';

describe('CheckoutShopComponent', () => {
  let component: CheckoutShopComponent;
  let fixture: ComponentFixture<CheckoutShopComponent>;

  beforeEach(async () => {
    configureTestBed(CheckoutShopComponent, CheckoutShopModule);
    await TestBed.compileComponents();
  });

  beforeEach(() => {
    fixture = TestBed.createComponent(CheckoutShopComponent);
    component = fixture.componentInstance;
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('validates Iranian national-code checksum', () => {
    expect(component.isValidIranianNationalCode('0123456789')).toBe(true);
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
    expect(component.validationErrors.State).toBe('استان را وارد کنید.');
    expect(component.validationErrors.address).toBe('نشانی تحویل را وارد کنید.');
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


  it('allows checkout when national code is omitted', () => {
    component.userInfo = {
      name: 'علی',
      lastName: 'رضایی',
      mobile: '09123456789',
      nationalCode: '',
      State: 'تهران',
      address: 'خیابان نمونه، پلاک ۱'
    };

    component.confirmAddressModal();

    expect(component.showConfirmAddress).toBe(true);
    expect(component.validationErrors).toEqual({});
  });

  it('normalizes missing last-count snapshots to numeric zero for API compatibility', () => {
    expect((component as any).normalizeLastCount(undefined)).toBe(0);
    expect((component as any).normalizeLastCount(null)).toBe(0);
    expect((component as any).normalizeLastCount(4)).toBe(4);
  });

  it('extracts field validation details from ASP.NET validation responses', () => {
    const message = (component as any).getOrderErrorMessage({
      error: { errors: { LastCount: ['The JSON value could not be converted to System.Int32.'] } }
    });
    expect(message).toContain('موجودی کالا');
  });

  it('trims valid customer details and opens address confirmation', () => {
    component.userInfo = {
      name: '  علی  ',
      lastName: ' رضایی ',
      mobile: ' 09123456789 ',
      nationalCode: '0123456789',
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
  });
});
