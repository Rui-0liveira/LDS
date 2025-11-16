import { Component } from '@angular/core';
import { AuthService } from '../../services/auth.service';
import { Router } from '@angular/router';

@Component({
    selector: 'app-login',
    templateUrl: './login.component.html',
    styleUrls: ['./login.component.css']
})
export class LoginComponent {
    email = '';
    password = '';
    error: string | null = null;
    loading = false;

    constructor(private auth: AuthService, private router: Router) { }

    submit() {
        this.error = null;
        this.loading = true;
        this.auth.login(this.email, this.password).subscribe({
            next: () => {
                this.loading = false;
                this.router.navigate(['/stand-orders']);
            },
            error: () => {
                this.loading = false;
                this.error = 'Invalid credentials';
            }
        });
    }
}
