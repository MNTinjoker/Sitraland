import { ComponentFixture, TestBed } from '@angular/core/testing';
import { AppComponent } from './app.component';
import { AppModule } from './app.module';
import { configureTestBed } from 'src/testing/test-helpers';

describe('AppComponent', () => {
  let component: AppComponent;
  let fixture: ComponentFixture<AppComponent>;

  beforeEach(async () => {
    configureTestBed(AppComponent, AppModule);
    await TestBed.compileComponents();
  });

  beforeEach(() => {
    fixture = TestBed.createComponent(AppComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('keeps the footer visible on storefront routes and hides it on auth routes', () => {
    expect(component.shouldShowFooter('/')).toBe(true);
    expect(component.shouldShowFooter('/product-cartegory/18')).toBe(true);
    expect(component.shouldShowFooter('/login')).toBe(false);
    expect(component.shouldShowFooter('/signup?returnUrl=%2Fbasket')).toBe(false);
  });
});