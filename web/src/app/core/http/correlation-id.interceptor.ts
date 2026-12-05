import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { APP_CONFIG } from '../config/app-config';

export const CORRELATION_HEADER = 'X-Correlation-ID';

/** A path on the SPA's own origin. "//host" and "/\\host" are protocol-relative URLs to another host. */
function isSameOriginPath(url: string): boolean {
  return url.startsWith('/') && !url.startsWith('//') && !url.startsWith('/\\');
}

/**
 * Tags every call to the TaskManager API with an X-Correlation-ID (S-01-07), which the API echoes and
 * logs (S-01-02). Calls to other origins are left untouched so the header never leaks to third parties.
 */
export const correlationIdInterceptor: HttpInterceptorFn = (request, next) => {
  const { apiBaseUrl } = inject(APP_CONFIG);
  const isApiCall = apiBaseUrl ? request.url.startsWith(`${apiBaseUrl}/`) : isSameOriginPath(request.url);
  if (!isApiCall || request.headers.has(CORRELATION_HEADER)) {
    return next(request);
  }

  return next(request.clone({ setHeaders: { [CORRELATION_HEADER]: crypto.randomUUID() } }));
};
