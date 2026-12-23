import {inject} from '@angular/core';
import {HttpErrorResponse, HttpInterceptorFn} from '@angular/common/http';
import {Store} from '@ngrx/store';
import {catchError, throwError} from 'rxjs';
import {Router} from "@angular/router";
import {AuthService} from "../service/auth.service";
import {AuthActions} from "../store/auth/auth.actions";
import {environment} from "../../environments/environment";

const publicAuthUrls = [
  '/User/login',
  '/User/subscribe',
  '/User/forgot-password',
  '/User/reset-password'
];

export const tokenInterceptor: HttpInterceptorFn = (request, next) => {
  const auth = inject(AuthService);
  const router = inject(Router);
  const store = inject(Store);

  const isApiRequest = request.url.startsWith(environment.webserviceurl);
  const isPublicAuthRequest = publicAuthUrls.some(publicUrl => request.url.includes(publicUrl));

  if (!isApiRequest || isPublicAuthRequest) {
    return next(request);
  }

  const token = auth.getActiveLoginToken();

  if (!token || !auth.isLoginStateValid()) {
    router.navigateByUrl('/login');
    return throwError(() => new Error('Token nicht mehr valide!'));
  }

  return next(request.clone({
    setHeaders: {
      Authorization: `Bearer ${token}`
    }
  })).pipe(
    catchError(error => {
      // token rejected by the server (expired or revoked): drop the local session once, then go to /login
      // (a failing logout call is handled by the logout effect itself)
      if (error instanceof HttpErrorResponse && error.status === 401
        && !request.url.includes('/User/logout') && auth.getActiveLoginToken()) {
        auth.saveLoginStateToLocalStorage(null);
        store.dispatch(AuthActions.sessionExpired());
      }
      return throwError(() => error);
    })
  );
};
