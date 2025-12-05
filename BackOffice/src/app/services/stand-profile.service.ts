import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';

/** Payload with optional fields available when editing a stand profile. */
interface StandEditDto {
  name?: string;
  email?: string;
  password?: string;
  type?: string;
}


@Injectable({
  providedIn: 'root'
})
/** Wraps profile management endpoints for stand operators. */
export class StandProfileService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiBaseUrl}/stands`;

  /**
   * Updates the stand information such as name, email or password.
   * @param standId Stand identifier performing the update.
   * @param dto Editable fields collected from the UI.
   */
  updateProfile(standId: string, dto: StandEditDto): Observable<any> {
    return this.http.post<any>(`${this.baseUrl}/${standId}/edit_info`, dto);
  }

  /**
   * Opens or closes a stand depending on the provided status flag.
   * @param standId Stand identifier.
   * @param status Desired status, typically OPEN or CLOSED.
   */
  toggleStandStatus(standId: string, status: string): Observable<any> {
    return this.http.post<any>(`${this.baseUrl}/${standId}/open_close`, { status });
  }
}
