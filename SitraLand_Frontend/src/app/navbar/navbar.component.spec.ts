import { AdminMenu } from './navbar.component';

describe('AdminMenu', () => {
  it('defines an icon and route for each admin section', () => {
    expect(AdminMenu.length).toBe(4);
    expect(AdminMenu.every(item => item.icon && item.link.startsWith('/admin/'))).toBe(true);
  });

  it('keeps the expected admin sections available', () => {
    expect(AdminMenu.map(item => item.text)).toEqual([
      'محصولات',
      'سفارشات',
      'مدیریت کاربران',
      'تنظیمات سایت'
    ]);
  });
});
