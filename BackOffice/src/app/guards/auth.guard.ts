import { Injectable } from '@angular/core';
import { CanActivate, ActivatedRouteSnapshot, Router, UrlTree } from '@angular/router';
import { Observable, of } from 'rxjs';
import { catchError, filter, map, take, timeout } from 'rxjs/operators';
import { AuthService } from '../services/auth.service';
import { CurrentUser } from '../models/user.model';

@Injectable({ providedIn: 'root' })
/** Guard that validates token presence and ensures the current user is loaded before navigation. */
export class AuthGuard implements CanActivate {
    constructor(private authService: AuthService, private router: Router) { }

    /**
     * Blocks activation when no token is found and waits for the AuthService to load the user otherwise.
     * @param route Target route snapshot so we can redirect back after login if needed.
     */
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

    /** Waits until AuthService emits a non-null CurrentUser or times out. */
    private waitForUser(): Observable<CurrentUser> {
        return this.authService.currentUser$.pipe(
            filter((u): u is CurrentUser => u !== null),
            take(1),
            timeout({ first: 4000 })
        );
    }
}

@Injectable({ providedIn: 'root' })
/** Guard that ensures the authenticated user matches one of the roles declared on the route. */
export class RoleGuard implements CanActivate {
    constructor(private authService: AuthService, private router: Router) { }

    /**
     * Validates the stored token and compares the loaded user type with the roles declared on the route.
     * @param route Route snapshot containing the roles metadata.
     */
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
