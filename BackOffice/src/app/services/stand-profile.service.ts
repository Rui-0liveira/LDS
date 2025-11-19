import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';

interface StandEditDto {
  name?: string;
  email?: string;
  password?: string;
  type?: string;
}

interface StandUpdateStatusDto {
  status: string;
}

@Injectable({
  providedIn: 'root'
})
export class StandProfileService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiBaseUrl}/stands`;

  updateProfile(standId: string, dto: StandEditDto): Observable<any> {
    return this.http.post<any>(`${this.baseUrl}/${standId}/edit_info`, dto);
  }

  toggleStandStatus(standId: string, status: string): Observable<any> {
    return this.http.post<any>(`${this.baseUrl}/${standId}/open_close`, { status });
  }
}
