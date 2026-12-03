import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { ApiClient } from './api-client';

describe('API transport', () => {
  let api: ApiClient;
  let http: HttpTestingController;
  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    api = TestBed.inject(ApiClient);
    http = TestBed.inject(HttpTestingController);
    api.csrf = 'test-csrf-token';
  });
  afterEach(() => http.verify());

  it('adds CSRF to JSON writes and handles an empty success response', async () => {
    const result = api.request('/expenses', 'POST', [{ merchant: 'Teszt' }]);
    const request = http.expectOne('/api/expenses');
    expect(request.request.headers.get('X-Szamlazo-Csrf')).toBe('test-csrf-token');
    expect(request.request.body).toEqual([{ merchant: 'Teszt' }]);
    request.flush(null, { status: 204, statusText: 'No Content' });
    await result;
  });

  it('keeps uploaded files as multipart data', async () => {
    const data = new FormData();
    data.set('file', new File(['synthetic'], 'receipt.png', { type: 'image/png' }));
    const result = api.request('/import', 'POST', data);
    const request = http.expectOne('/api/import');
    expect(request.request.body).toBe(data);
    expect(request.request.headers.has('Content-Type')).toBe(false);
    expect(request.request.headers.get('X-Szamlazo-Csrf')).toBe('test-csrf-token');
    request.flush({ rows: [], warnings: [], text: null });
    await result;
  });

  it('notifies the session when authorization expires and preserves API problem details', async () => {
    const result = api.request('/dashboard');
    const assertion = expect(result).rejects.toThrow('Újra be kell jelentkezni.');
    http
      .expectOne('/api/dashboard')
      .flush({ detail: 'Újra be kell jelentkezni.' }, { status: 401, statusText: 'Unauthorized' });
    await assertion;
    expect(api.expired()).toBe(1);
  });
});
