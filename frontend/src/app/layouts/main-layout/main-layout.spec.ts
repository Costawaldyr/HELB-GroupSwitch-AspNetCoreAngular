import { provideHttpClient } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { MainLayout } from './main-layout';

describe('MainLayout', () => {
  it('renders the route outlet inside the main content', async () => {
    await TestBed.configureTestingModule({
      imports: [MainLayout],
      providers: [provideRouter([]), provideHttpClient()],
    }).compileComponents();
    const fixture = TestBed.createComponent(MainLayout);
    await fixture.whenStable();
    expect(fixture.nativeElement.querySelector('main > router-outlet')).not.toBeNull();
  });
});
