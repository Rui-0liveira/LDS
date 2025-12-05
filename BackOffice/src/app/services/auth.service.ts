import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { BehaviorSubject, Observable, tap } from 'rxjs';
import { CurrentUser } from '../models/user.model';
import { environment } from '../../environments/environment';

/** Represents the JWT tokens returned by the authentication endpoint. */
interface AuthResponseDto { access: string; refresh: string; }

@Injectable({ providedIn: 'root' })
/** Provides authentication helpers including login, logout and current-user loading. */
export class AuthService {
    private currentUserSubject = new BehaviorSubject<CurrentUser | null>(null);
    currentUser$ = this.currentUserSubject.asObservable();

    private baseUrl = `${environment.apiBaseUrl}/auth`;

    constructor(private http: HttpClient) { }

    /**
     * Attempts to authenticate the user and stores the returned access token.
     * @param Email Email credential supplied by the user.
     * @param Password Password credential supplied by the user.
     */
    login(Email: string, Password: string): Observable<AuthResponseDto> {
        return this.http.post<AuthResponseDto>(`${this.baseUrl}/login`, { Email, Password }).pipe(
            tap(res => {
                localStorage.setItem('token', res.access);
                this.fetchCurrentUser().subscribe();
            })
        );
    }

    /** Clears the token and current user information from local state. */
    logout(): void {
        localStorage.removeItem('token');
        this.currentUserSubject.next(null);
    }

    /**
     * Fetches the authenticated user profile from the backend and updates the BehaviorSubject.
     */
    fetchCurrentUser(): Observable<CurrentUser> {
        return this.http.get<CurrentUser>(`${this.baseUrl}/me`).pipe(
            tap(user => this.currentUserSubject.next(user))
        );
    }

    /** Loads the current user if a token already exists in localStorage (e.g., refreshing the browser). */
    loadCurrentUserIfTokenPresent(): void {
        const token = localStorage.getItem('token');
        if (token && !this.currentUserSubject.value) {
            this.fetchCurrentUser().subscribe({ error: () => this.logout() });
        }
    }
}
