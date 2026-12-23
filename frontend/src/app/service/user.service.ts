import {Injectable} from '@angular/core';
import { HttpClient } from "@angular/common/http";
import {Observable} from "rxjs";
import {environment} from "../../environments/environment";
import {AdminUser} from "../entities/user";
import {catchError} from "rxjs/operators";
import {HttpErrorHandlerService} from "./http-error-handler.service";

@Injectable({
  providedIn: 'root'
})
export class UserService {
  private api = `${environment.webserviceurl}`;

  constructor(private httpClient: HttpClient, private httpErrorHandler: HttpErrorHandlerService) {
  }

  // administration (rôle ROLE_ADMIN)
  getAdminUsers() {
    return this.httpClient.get<AdminUser[]>(`${this.api}/User`).pipe(
      catchError(error => this.httpErrorHandler.handle(error))
    );
  }

  // mailSent est renvoyé quand l'approbation d'une demande doit être annoncée par courriel
  approveUser(id: number) {
    return this.httpClient.post<{mailSent: boolean} | null>(`${this.api}/User/${id}/approve`, null).pipe(
      catchError(error => this.httpErrorHandler.handle(error))
    );
  }

  blockUser(id: number) {
    return this.admin(this.httpClient.post<void>(`${this.api}/User/${id}/block`, null));
  }

  setAdmin(id: number, isAdmin: boolean) {
    const url = `${this.api}/User/${id}/admin`;
    return this.admin(isAdmin ? this.httpClient.post<void>(url, null) : this.httpClient.delete<void>(url));
  }

  removeUser(id: number) {
    return this.admin(this.httpClient.delete<void>(`${this.api}/User/${id}`));
  }

  private admin(request: Observable<void>) {
    return request.pipe(catchError(error => this.httpErrorHandler.handle(error)));
  }

}
