import {Component, OnInit, signal} from '@angular/core';
import {DatePipe} from '@angular/common';
import {Observable} from 'rxjs';
import {ConfirmationService, MessageService, PrimeTemplate} from 'primeng/api';
import {TableModule} from 'primeng/table';
import {TranslatePipe, TranslateService} from '@ngx-translate/core';
import {AdminUser} from '../../../entities/user';
import {UserService} from '../../../service/user.service';

@Component({
    selector: 'app-user',
    templateUrl: './user.component.html',
    styleUrls: ['./user.component.scss'],
    imports: [TableModule, PrimeTemplate, DatePipe, TranslatePipe]
})
export class UserComponent implements OnInit {
  readonly users = signal<AdminUser[]>([]);

  constructor(private userService: UserService, private confirmationService: ConfirmationService,
              private translate: TranslateService, private messageService: MessageService) {
  }

  ngOnInit(): void {
    this.load();
  }

  approve(user: AdminUser) {
    this.userService.approveUser(user.id).subscribe({
      next: response => {
        if (response && !response.mailSent) {
          this.messageService.add({severity: 'warn', summary: this.translate.instant('admin-user.mailFailed')});
        }
        this.load();
      },
      error: () => this.load()
    });
  }

  block(user: AdminUser) {
    this.run(this.userService.blockUser(user.id));
  }

  toggleAdmin(user: AdminUser) {
    this.run(this.userService.setAdmin(user.id, !user.isAdmin));
  }

  /** Refuses a pending request or deletes an account, after confirmation. */
  remove(user: AdminUser) {
    this.confirmationService.confirm({
      message: this.translate.instant('admin-user.confirm', {username: user.username}),
      header: this.translate.instant(user.status === 'pending' ? 'admin-user.reject' : 'admin-user.delete'),
      acceptLabel: this.translate.instant('admin-user.yes'),
      rejectLabel: this.translate.instant('admin-user.no'),
      accept: () => this.run(this.userService.removeUser(user.id))
    });
  }

  private run(action: Observable<void>) {
    // errors are already shown by the service; reload in both cases to show the real state
    action.subscribe({next: () => this.load(), error: () => this.load()});
  }

  private load() {
    this.userService.getAdminUsers().subscribe({
      // pending requests first
      next: users => this.users.set([...users].sort((a, b) => Number(b.status === 'pending') - Number(a.status === 'pending'))),
      error: () => this.users.set([])
    });
  }
}
