import { Injectable } from '@angular/core';
import { CanActivate, ActivatedRouteSnapshot, Router, UrlTree } from '@angular/router';
import { Observable, of } from 'rxjs';
import { catchError, filter, map, take, timeout } from 'rxjs/operators';
import { AuthService } from '../services/auth.service';
import { CurrentUser } from '../models/user.model';

@Injectable({ providedIn: 'root' })
export class AuthGuard implements CanActivate {
    constructor(private authService: AuthService, private router: Router) { }

    canActivate(route: ActivatedRouteSnapshot): Observable<boolean | UrlTree> {
        const token = localStorage.getItem('token');
        if (!token) {
            return of(this.router.createUrlTree(['/login'], { queryParams: { r: route?.url?.join('/') } }));
        }

        this.authService.loadCurrentUserIfTokenPresent();

        return this.waitForUser().pipe(
            map(() => true),
            catchError(() => of(this.router.createUrlTree(['/login'])))
        );
    }

    private waitForUser(): Observable<CurrentUser> {
        return this.authService.currentUser$.pipe(
            filter((u): u is CurrentUser => u !== null),
            take(1),
            timeout({ first: 4000 })
        );
    }
}

@Injectable({ providedIn: 'root' })
export class RoleGuard implements CanActivate {
    constructor(private authService: AuthService, private router: Router) { }

    canActivate(route: ActivatedRouteSnapshot): Observable<boolean | UrlTree> {
        const token = localStorage.getItem('token');
        if (!token) {
            return of(this.router.createUrlTree(['/login']));
        }

        const allowed: string[] = route.data?.['roles'] || [];
        this.authService.loadCurrentUserIfTokenPresent();

        return this.authService.currentUser$.pipe(
            filter((u): u is CurrentUser => u !== null),
            take(1),
            map(user => {
                if (allowed.length === 0 || allowed.includes(user.userType)) {
                    return true;
                }
                return this.router.createUrlTree(['/login']);
            }),
            catchError(() => of(this.router.createUrlTree(['/login'])))
        );
    }
}
