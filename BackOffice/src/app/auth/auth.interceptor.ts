import { Injectable } from '@angular/core';
import { HttpInterceptor, HttpRequest, HttpHandler, HttpEvent } from '@angular/common/http';
import { Observable } from 'rxjs';

@Injectable()
/** Adds the Authorization header with the stored JWT to outgoing HTTP requests. */
export class AuthInterceptor implements HttpInterceptor {
  /**
   * Intercepts requests, skipping auth endpoints, and attaches the Bearer token when available.
   * @param req Original HTTP request.
   * @param next Next handler in the interceptor chain.
   */
  intercept(req: HttpRequest<any>, next: HttpHandler): Observable<HttpEvent<any>> {
    if (req.url.endsWith('/login') || req.url.endsWith('/register')) {
      return next.handle(req);
    }

    const token = localStorage.getItem('token');
    if (token) {
      const cloned = req.clone({
        setHeaders: { Authorization: `Bearer ${token}` }
      });
      return next.handle(cloned);
    }

    return next.handle(req);
  }
}
