import {Component} from '@angular/core';
import {FormsModule} from '@angular/forms';
import {ActivatedRoute, Router, RouterLink} from '@angular/router';
import {MessageService} from 'primeng/api';
import {Password} from 'primeng/password';
import {TranslatePipe, TranslateService} from '@ngx-translate/core';
import {AuthService} from '../../../service/auth.service';

/** Target of the link sent by mail: /reset-password#id=…&token=… */
@Component({
    selector: 'app-reset-password',
    imports: [FormsModule, RouterLink, Password, TranslatePipe],
    template: `
      <form class="max-w-xl m-auto" #form="ngForm" (ngSubmit)="save()">
        <div class="mt-2 mb-6">
          <label class="block text-gray-500 font-bold mb-1" for="password">{{ 'password.new' | translate }}</label>
          <p-password inputId="password" name="password" required [(ngModel)]="password"
                      [style]="{'width': '100%'}" [inputStyle]="{'width': '100%'}"
                      [feedback]="false" [toggleMask]="true"/>
        </div>
        <button type="submit" [disabled]="form.invalid" class="bg-lime-400 rounded-lg px-2 py-2 text-center">
          {{ 'password.save' | translate }}
        </button>
        <div class="text-xs my-2">
          <a routerLink="/forgot-password" class="text-lime-600">{{ 'password.again' | translate }}</a>
        </div>
      </form>
    `
})
export class ResetPasswordComponent {
  password = '';
  private readonly link: URLSearchParams;

  constructor(route: ActivatedRoute, private router: Router, private authService: AuthService,
              private messageService: MessageService, private translate: TranslateService) {
    this.link = new URLSearchParams(route.snapshot.fragment ?? '');
  }

  save() {
    this.authService.resetPassword(Number(this.link.get('id')), this.link.get('token') ?? '', this.password).subscribe({
      next: () => {
        this.messageService.add({severity: 'success', summary: this.translate.instant('password.done')});
        this.router.navigateByUrl('/login');
      },
      // errors are already shown by the service
      error: () => undefined
    });
  }
}
