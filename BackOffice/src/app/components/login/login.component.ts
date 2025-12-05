import { Component } from '@angular/core';
import { AuthService } from '../../services/auth.service';
import { Router } from '@angular/router';
import { filter, switchMap, take, catchError } from 'rxjs/operators';
import { EMPTY } from 'rxjs';

@Component({
    selector: 'app-login',
    templateUrl: './login.component.html',
    styleUrls: ['./login.component.css']
})
/** Handles the authentication form workflow for all user types. */
export class LoginComponent {
    email = '';
    password = '';
    error: string | null = null;
    loading = false;

    constructor(private auth: AuthService, private router: Router) { }

    /** Executes the login flow and routes the user to the screen that matches their role. */
    submit() {
        this.error = null;
        this.loading = true;
        this.auth
            .login(this.email, this.password)
            .pipe(
                switchMap(() =>
                    this.auth.currentUser$.pipe(filter(u => u !== null), take(1))
                ),
                catchError(() => {
                    this.loading = false;
                    this.error = 'Invalid credentials';
                    return EMPTY;
                })
            )
            .subscribe(user => {
                this.loading = false;
                console.log('Logged in user:', user);
                if (user.userType === 'Stand') {
                    this.router.navigate(['/stand-orders']);
                } else if (user.userType === 'Admin') {
                    this.router.navigate(['/admin']);
                } else if (user.userType === 'Event') {
                    this.router.navigate(['/event']);
                } else {
                    this.auth.logout();
                    this.router.navigate(['/login']);
                }
            });
    }
}
