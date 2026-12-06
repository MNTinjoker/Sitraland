import { AdminMenu } from './navbar.component';

describe('AdminMenu', () => {
  it('defines an icon and route for each admin section', () => {
    expect(AdminMenu.length).toBe(7);
    expect(AdminMenu.every(item => item.icon && item.link.startsWith('/admin/'))).toBe(true);
  });

  it('keeps the expected admin sections available', () => {
    expect(AdminMenu.map(item => item.text)).toEqual([
      'داشبورد',
      'محصولات',
      'دسته‌بندی‌ها',
      'کارت‌های سفارشی',
      'سفارشات',
      'مدیریت کاربران',
      'تنظیمات سایت'
    ]);
  });
});
