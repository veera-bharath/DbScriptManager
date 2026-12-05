import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ApiClient, ApiError } from './api-client';

describe('ApiClient', () => {
  let client: ApiClient;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    client = TestBed.inject(ApiClient);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('posts to the action route and returns the output', async () => {
    const result = client.call<string[]>('Projects/GetAllProjects', { search: 'x' });

    const request = http.expectOne('/v1/Projects/GetAllProjects');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({ search: 'x' });
    request.flush({ success: true, message: 'Success', responseCode: 200, output: ['a'] });

    expect(await result).toEqual(['a']);
  });

  it('turns a failure envelope into an ApiError with field errors', async () => {
    const result = client.call('Projects/CreateProject', { name: '' });

    http.expectOne('/v1/Projects/CreateProject').flush(
      { success: false, message: 'One or more validation errors occurred.', responseCode: 400, errors: { Name: ['Name is required.'] } },
      { status: 400, statusText: 'Bad Request' }
    );

    const error = await result.catch((e: unknown) => e);
    expect(error).toBeInstanceOf(ApiError);
    expect((error as ApiError).status).toBe(400);
    expect((error as ApiError).fieldErrors['Name']).toEqual(['Name is required.']);
  });
});
