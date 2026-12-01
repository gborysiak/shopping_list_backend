import {Component, OnInit} from '@angular/core';
import {Store} from "@ngrx/store";
import {MessageService} from "primeng/api";
import {User} from "../../../entities/user";
import { FormBuilder, FormGroup, Validators, FormsModule, ReactiveFormsModule } from "@angular/forms";
import {Router, RouterLink} from "@angular/router";
import {AuthActions} from "../../../store/auth/auth.actions";
import { Bind } from 'primeng/bind';
import { Password } from 'primeng/password';
import { InputText } from 'primeng/inputtext';
import { TranslatePipe } from '@ngx-translate/core';

@Component({
    selector: 'app-login',
    templateUrl: './login.component.html',
    styleUrls: ['./login.component.scss'],
    imports: [FormsModule, ReactiveFormsModule, Bind, Password, InputText, TranslatePipe, RouterLink]
})
export class LoginComponent implements OnInit {
  user?: User;
  loginForm: FormGroup = this.formBuilder.group({
    username: ['', Validators.required],
    password: ['', Validators.required]
  });

  constructor(private formBuilder: FormBuilder, private store: Store, private router: Router, private messageService: MessageService) {
  }

  ngOnInit(): void {
    const user: User = {
      username: '',
      password: ''
    }
    this.loginForm.patchValue(user);
  }

  login() {
    const formValue = this.loginForm.getRawValue();
    const user: User = {...formValue};

    this.store.dispatch(AuthActions.login({data: user}));
  }

  reset() {
    this.ngOnInit();
  }

  register() {
    this.router.navigateByUrl("/register")
  }
}
