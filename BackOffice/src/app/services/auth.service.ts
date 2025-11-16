import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { BehaviorSubject, Observable, tap } from 'rxjs';
import { CurrentUser } from '../models/user.model';
import { environment } from '../../environments/environment';

interface AuthResponseDto { access: string; refresh: string; }

@Injectable({ providedIn: 'root' })
export class AuthService {
    private currentUserSubject = new BehaviorSubject<CurrentUser | null>(null);
    currentUser$ = this.currentUserSubject.asObservable();

    private baseUrl = `${environment.apiBaseUrl}/auth`;

    constructor(private http: HttpClient) { }

    login(Email: string, Password: string): Observable<AuthResponseDto> {
        return this.http.post<AuthResponseDto>(`${this.baseUrl}/login`, { Email, Password }).pipe(
            tap(res => {
                localStorage.setItem('token', res.access);
                this.fetchCurrentUser().subscribe();
            })
        );
    }

    logout(): void {
        localStorage.removeItem('token');
        this.currentUserSubject.next(null);
    }

    fetchCurrentUser(): Observable<CurrentUser> {
        return this.http.get<CurrentUser>(`${this.baseUrl}/me`).pipe(
            tap(user => this.currentUserSubject.next(user))
        );
    }

    loadCurrentUserIfTokenPresent(): void {
        const token = localStorage.getItem('token');
        if (token && !this.currentUserSubject.value) {
            this.fetchCurrentUser().subscribe({ error: () => this.logout() });
        }
    }
}
