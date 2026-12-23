import {Component, OnInit} from '@angular/core';
import {FormBuilder, ReactiveFormsModule, Validators} from '@angular/forms';
import {Store} from '@ngrx/store';
import {take} from 'rxjs';
import {MessageService} from 'primeng/api';
import {InputText} from 'primeng/inputtext';
import {Password} from 'primeng/password';
import {TranslatePipe, TranslateService} from '@ngx-translate/core';
import {ProfileService} from '../../../service/profile.service';
import {selectLogin} from '../../../store/auth/auth.selectors';
import {AuthActions} from '../../../store/auth/auth.actions';

@Component({
    selector: 'app-profile-edit',
    templateUrl: './profile-edit.component.html',
    styleUrls: ['./profile-edit.component.scss'],
    imports: [ReactiveFormsModule, InputText, Password, TranslatePipe]
})
export class ProfileEditComponent implements OnInit {
  username = '';
  readonly profileForm;

  constructor(private store: Store, fb: FormBuilder, private profileService: ProfileService,
              private messageService: MessageService, private translate: TranslateService) {
    this.profileForm = fb.nonNullable.group({
      name: ['', [Validators.required, Validators.maxLength(100)]],
      email: ['', [Validators.required, Validators.email, Validators.maxLength(100)]],
      currentPassword: ['', Validators.required],
      newPassword: ['']
    });
  }

  ngOnInit(): void {
    this.profileService.loadProfile().subscribe({
      next: profile => {
        this.username = profile.username;
        this.profileForm.patchValue(profile);
      },
      // errors are already shown by the service
      error: () => undefined
    });
  }

  onSubmit() {
    const change = this.profileForm.getRawValue();

    this.profileService.saveProfile(change).subscribe({
      next: ({passwordChanged}) => {
        this.messageService.add({
          severity: 'success',
          summary: this.translate.instant(passwordChanged ? 'profile.passwordSaved' : 'profile.saved')
        });

        if (passwordChanged) {
          // the server revoked every token: sign in again with the new password
          this.store.dispatch(AuthActions.logout());
          return;
        }

        this.store.select(selectLogin).pipe(take(1)).subscribe(user => {
          if (user) {
            this.store.dispatch(AuthActions.profileUpdated({data: {...user, name: change.name, email: change.email}}));
          }
        });
        // reset, not patch: the emptied fields must not show as invalid
        this.profileForm.controls.currentPassword.reset();
        this.profileForm.controls.newPassword.reset();
      },
      error: () => undefined
    });
  }
}
