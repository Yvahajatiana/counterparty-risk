import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { CSRF_HEADER, csrfInterceptor } from './csrf.interceptor';

describe('csrfInterceptor', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([csrfInterceptor])),
        provideHttpClientTesting(),
      ],
    });
  });

  it('adds X-CSRF: 1 to same-origin /api and /bff calls', () => {
    const http = TestBed.inject(HttpClient);
    const controller = TestBed.inject(HttpTestingController);

    http.get('/api/dashboard/summary').subscribe();
    http.get('/bff/user').subscribe();

    expect(controller.expectOne('/api/dashboard/summary').request.headers.get(CSRF_HEADER)).toBe(
      '1',
    );
    expect(controller.expectOne('/bff/user').request.headers.get(CSRF_HEADER)).toBe('1');
  });

  it('never sends the header to another origin or path', () => {
    const http = TestBed.inject(HttpClient);
    const controller = TestBed.inject(HttpTestingController);

    http.get('https://evil.example/api/x').subscribe();
    http.get('/apix').subscribe();

    expect(
      controller.expectOne('https://evil.example/api/x').request.headers.has(CSRF_HEADER),
    ).toBe(false);
    expect(controller.expectOne('/apix').request.headers.has(CSRF_HEADER)).toBe(false);
  });
});
