import {Injectable} from '@angular/core';
import {HttpClient} from "@angular/common/http";
import {catchError} from "rxjs/operators";
import {environment} from "../../environments/environment";
import {HttpErrorHandlerService} from "./http-error-handler.service";

export interface Profile {
  username: string;
  name: string;
  email: string;
}

export interface ProfileChange {
  name: string;
  email: string;
  currentPassword: string;
  /** empty: the password stays unchanged */
  newPassword?: string;
}

@Injectable({
  providedIn: 'root'
})
export class ProfileService {
  private api = `${environment.webserviceurl}/profil`;

  constructor(private httpClient: HttpClient, private httpErrorHandler: HttpErrorHandlerService) {
  }

  loadProfile() {
    return this.httpClient.get<Profile>(this.api).pipe(
      catchError(error => this.httpErrorHandler.handle(error))
    );
  }

  saveProfile(change: ProfileChange) {
    return this.httpClient.put<{passwordChanged: boolean}>(this.api, change).pipe(
      // the API explains refusals (wrong current password, weak new one) as plain text
      catchError(error => typeof error.error === 'string'
        ? this.httpErrorHandler.handleWithSummary(error, error.error)
        : this.httpErrorHandler.handle(error))
    );
  }
}
