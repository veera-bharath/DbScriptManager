import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { ResponseModel } from './api-types';

/** A failed API call, carrying the server's message and any field errors. */
export class ApiError extends Error {
  constructor(
    message: string,
    readonly status: number,
    readonly fieldErrors: Record<string, string[]> = {}
  ) {
    super(message);
  }

  get isConflict(): boolean {
    return this.status === 409;
  }
}

/**
 * Calls the API using POST v1/<Controller>/<Action> and answers with a ResponseModel whose `output` is the result.
 */
@Injectable({ providedIn: 'root' })
export class ApiClient {
  private readonly http = inject(HttpClient);

  async call<T>(action: string, body: object = {}): Promise<T> {
    try {
      const response = await firstValueFrom(this.http.post<ResponseModel<T>>(`/v1/${action}`, body));
      return response.output as T;
    } catch (error) {
      throw toApiError(error);
    }
  }
}

function toApiError(error: unknown): ApiError {
  if (!(error instanceof HttpErrorResponse)) {
    return new ApiError('Unexpected error.', 0);
  }

  const body = error.error as Partial<ResponseModel<unknown>> | null;
  const message = body?.message || defaultMessage(error.status);
  return new ApiError(message, error.status, body?.errors ?? {});
}

function defaultMessage(status: number): string {
  switch (status) {
    case 0:
      return 'The server could not be reached.';
    case 401:
      return 'Please sign in again.';
    case 403:
      return 'You are not allowed to do this.';
    case 429:
      return 'Too many attempts. Wait a minute and try again.';
    default:
      return 'Something went wrong. Please try again.';
  }
}
