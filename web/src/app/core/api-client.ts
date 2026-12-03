import { Injectable, inject, signal } from '@angular/core';
import { HttpClient, HttpErrorResponse, HttpHeaders } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';

export class ApiRequestError extends Error {
  constructor(
    readonly status: number,
    message: string,
  ) {
    super(message);
  }
}

@Injectable({ providedIn: 'root' })
export class ApiClient {
  private readonly http = inject(HttpClient);
  readonly expired = signal(0);
  csrf = '';

  async request<T = void>(path: string, method = 'GET', body?: unknown): Promise<T> {
    let headers = new HttpHeaders();
    if (method !== 'GET') headers = headers.set('X-Szamlazo-Csrf', this.csrf);
    try {
      return await firstValueFrom(this.http.request<T>(method, '/api' + path, { body, headers }));
    } catch (error) {
      if (!(error instanceof HttpErrorResponse)) throw error;
      if (error.status === 401) this.expired.update((value) => value + 1);
      const fallback =
        error.status === 0
          ? 'A kiszolgáló nem érhető el. Próbáld újra.'
          : error.status === 429
            ? 'Túl sok kérés érkezett. Próbáld újra később.'
            : error.status === 413
              ? 'A fájl túl nagy. Legfeljebb 12 MB tölthető fel.'
              : error.status === 401
                ? 'A munkamenet lejárt. Jelentkezz be újra.'
                : 'A művelet sikertelen. Próbáld újra.';
      throw new ApiRequestError(
        error.status,
        error.error?.message ?? error.error?.detail ?? error.error?.title ?? fallback,
      );
    }
  }
}
