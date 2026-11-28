import { HttpInterceptorFn } from '@angular/common/http';

/** Header required by the BFF on every /api and /bff call (docs/security/bff-contract.md, SEC-038). */
export const CSRF_HEADER = 'X-CSRF';

/**
 * Adds `X-CSRF: 1` to same-origin calls to the BFF. Relative URLs only: the header is never sent to
 * another origin, and a cross-site page cannot set it without a CORS preflight (CORS is disabled).
 */
export const csrfInterceptor: HttpInterceptorFn = (request, next) => {
  const sameOriginBffCall = /^\/(api|bff)(\/|\?|$)/.test(request.url);
  return next(sameOriginBffCall ? request.clone({ setHeaders: { [CSRF_HEADER]: '1' } }) : request);
};
