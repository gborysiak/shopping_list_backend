import {Injectable} from '@angular/core';
import {Actions, createEffect, ofType} from '@ngrx/effects';
import {catchError, map, concatMap, tap} from 'rxjs/operators';
import {Router} from "@angular/router";
import {AuthService} from "../../service/auth.service";
import {AuthActions} from "./auth.actions";
import {of} from "rxjs";
import {MessageService} from "primeng/api";
import {TranslateService} from "@ngx-translate/core";

@Injectable()
export class AuthEffects {
  
  private txtRegistration  = 'auth.registration';
  private txtAutherror  = 'auth.autherror';
  private txtSessionExpired = 'auth.sessionExpired';
  private message= '';

  register$ = createEffect(() => {
    return this.actions$.pipe(
      ofType(AuthActions.register),
      map(action => action.data),
      concatMap(inputData => this.loginService.register(inputData).pipe(
        map(data => AuthActions.registerSuccess({data: data})),
        catchError(error => of(AuthActions.registerFailure({error})))
      ))
    )
  });

  registerSuccess$ = createEffect(() =>
    this.actions$.pipe(
      ofType(AuthActions.registerSuccess),
      tap(() => {
        this.messageService.clear();
        this.message = this.translate.instant(this.txtRegistration);
        this.messageService.add({
          severity: 'success',
          summary: this.message
        });
        this.router.navigateByUrl("/login");
      }),
    ), {dispatch: false});

  login$ = createEffect(() => {
    return this.actions$.pipe(
      ofType(AuthActions.login),
      map(action => action.data),
      concatMap(inputData => this.loginService.login(inputData).pipe(
        map(data => AuthActions.loginSuccess({data: data})),
        catchError(error => of(AuthActions.loginFailure({error})))
      ))
    )
  });

  loginSuccess$ = createEffect(() =>
    
    this.actions$.pipe(
      ofType(AuthActions.loginSuccess),
      tap((action) => {
        this.loginService.saveLoginStateToLocalStorage(action.data);
        this.router.navigateByUrl("/home");
      }),
    ), {dispatch: false});

  refreshToken$ = createEffect(() => {
    return this.actions$.pipe(
      ofType(AuthActions.refreshToken),
      map(action => action.data),
      concatMap(inputData => this.loginService.refreshToken(inputData).pipe(
        map(data => AuthActions.refreshTokenSuccess({data: data})),
        catchError(error => of(AuthActions.refreshTokenFailure({error})))
      ))
    )
  });

  refreshTokenSuccess$ = createEffect(() =>
    this.actions$.pipe(
      ofType(AuthActions.refreshTokenSuccess),
      tap((action) => {
        this.loginService.saveLoginStateToLocalStorage(action.data);
      }),
    ), {dispatch: false});

  loginFailure = createEffect(() =>
    this.actions$.pipe(
      ofType(AuthActions.loginFailure),
      tap(() => {
        this.messageService.clear();
        this.message = this.translate.instant(this.txtAutherror);
        this.messageService.add({
          severity: 'error',
          summary:  this.message
        });
      }),
    ), {dispatch: false});

  logout$ = createEffect(() => {
    return this.actions$.pipe(
      ofType(AuthActions.logout),
      // revoke the token server-side; if that fails (network, already expired) we still log out locally
      concatMap(() => this.loginService.logout().pipe(catchError(() => of(null)))),
      map(() => AuthActions.logoutSuccess()),
      tap(() => {
        this.loginService.saveLoginStateToLocalStorage(null);
        this.router.navigateByUrl("/login");
      }),
    )
  });

  sessionExpired$ = createEffect(() =>
    this.actions$.pipe(
      ofType(AuthActions.sessionExpired),
      tap(() => {
        this.messageService.clear();
        this.messageService.add({severity: 'warn', summary: this.translate.instant(this.txtSessionExpired)});
        this.router.navigateByUrl("/login");
      }),
    ), {dispatch: false});


  constructor(private actions$: Actions, private messageService: MessageService, private router: Router, 
    private loginService: AuthService, private translate: TranslateService) {}
}
