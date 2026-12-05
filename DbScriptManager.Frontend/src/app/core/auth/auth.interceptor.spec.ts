import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { authInterceptor } from './auth.interceptor';
import { AuthService } from './auth.service';

describe('authInterceptor', () => {
  let http: HttpClient;
  let backend: HttpTestingController;
  let token: string | null;
  let refreshResult: boolean;
  let refreshCalls: number;

  beforeEach(() => {
    token = 'old-token';
    refreshResult = true;
    refreshCalls = 0;
    const fakeAuth = {
      token: () => token,
      refresh: async () => {
        refreshCalls++;
        token = refreshResult ? 'new-token' : null;
        return refreshResult;
      }
    };

    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
        { provide: AuthService, useValue: fakeAuth }
      ]
    });
    http = TestBed.inject(HttpClient);
    backend = TestBed.inject(HttpTestingController);
  });

  afterEach(() => backend.verify());

  it('adds the bearer token and the web client marker', () => {
    firstValueFrom(http.post('/v1/Projects/GetAllProjects', {}));

    const request = backend.expectOne('/v1/Projects/GetAllProjects');
    expect(request.request.headers.get('Authorization')).toBe('Bearer old-token');
    expect(request.request.headers.get('X-Client')).toBe('web');
    request.flush({});
  });

  it('refreshes once on 401 and retries with the new token', async () => {
    const result = firstValueFrom(http.post('/v1/Projects/GetAllProjects', {}));

    backend.expectOne('/v1/Projects/GetAllProjects').flush(null, { status: 401, statusText: 'Unauthorized' });
    await Promise.resolve();
    await Promise.resolve();
    const retry = backend.expectOne('/v1/Projects/GetAllProjects');
    expect(retry.request.headers.get('Authorization')).toBe('Bearer new-token');
    retry.flush({ ok: true });

    expect(await result).toEqual({ ok: true });
    expect(refreshCalls).toBe(1);
  });

  it('sends the user to sign-in when the refresh fails', async () => {
    refreshResult = false;
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    const result = firstValueFrom(http.post('/v1/Projects/GetAllProjects', {})).catch((e: unknown) => e);

    backend.expectOne('/v1/Projects/GetAllProjects').flush(null, { status: 401, statusText: 'Unauthorized' });

    await result;
    expect(navigate).toHaveBeenCalledWith(['/login'], expect.anything());
  });

  it('does not try to refresh when the login itself is rejected', async () => {
    const result = firstValueFrom(http.post('/v1/Auth/Login', {})).catch((e: unknown) => e);

    backend.expectOne('/v1/Auth/Login').flush(null, { status: 401, statusText: 'Unauthorized' });

    await result;
    expect(refreshCalls).toBe(0);
  });

  it('leaves non-API requests alone', () => {
    firstValueFrom(http.get('/assets/x.json'));

    const request = backend.expectOne('/assets/x.json');
    expect(request.request.headers.has('Authorization')).toBe(false);
    request.flush({});
  });
});
