import {Component, signal} from '@angular/core';
import {FormsModule} from '@angular/forms';
import {RouterLink} from '@angular/router';
import {InputText} from 'primeng/inputtext';
import {TranslatePipe} from '@ngx-translate/core';
import {AuthService} from '../../../service/auth.service';

@Component({
    selector: 'app-forgot-password',
    imports: [FormsModule, RouterLink, InputText, TranslatePipe],
    template: `
      <form class="max-w-xl m-auto" #form="ngForm" (ngSubmit)="send()">
        @if (sent()) {
          <p class="mt-2 mb-6 text-gray-600">{{ 'password.sent' | translate }}</p>
        } @else {
          <div class="mt-2 mb-6">
            <label class="block text-gray-500 font-bold mb-1" for="login">{{ 'password.login' | translate }}</label>
            <input id="login" name="login" class="w-full" type="text" pInputText required maxlength="100" [(ngModel)]="login"/>
          </div>
          <button type="submit" [disabled]="form.invalid" class="bg-lime-400 rounded-lg px-2 py-2 text-center">
            {{ 'password.send' | translate }}
          </button>
        }
        <div class="text-xs my-2">
          <a routerLink="/login" class="text-lime-600">{{ 'password.back' | translate }}</a>
        </div>
      </form>
    `
})
export class ForgotPasswordComponent {
  login = '';
  readonly sent = signal(false);

  constructor(private authService: AuthService) {
  }

  send() {
    // errors are already shown by the service
    this.authService.forgotPassword(this.login).subscribe({next: () => this.sent.set(true), error: () => undefined});
  }
}
