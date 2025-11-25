import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { StandFeedPost, CreateFeedPostDto } from '../models/stand-feed.model';
import { environment } from '../../environments/environment';

@Injectable({ providedIn: 'root' })
export class StandFeedService {
  private base = `${environment.apiBaseUrl}/stands`;

  constructor(private http: HttpClient) { }

  getFeed(standId: string): Observable<StandFeedPost[]> {
    return this.http.get<StandFeedPost[]>(`${this.base}/view_feed/${standId}`);
  }

  createPost(standId: string, text: string): Observable<StandFeedPost> {
    const dto: CreateFeedPostDto = { text };
    return this.http.post<StandFeedPost>(`${this.base}/${standId}/make_post`, dto);
  }

  editPost(standId: string, postId: string, text: string): Observable<StandFeedPost> {
    const dto: CreateFeedPostDto = { text };
    return this.http.post<StandFeedPost>(`${this.base}/${standId}/edit_post/${postId}`, dto);
  }

  deletePost(standId: string, postId: string): Observable<void> {
    return this.http.post<void>(`${this.base}/${standId}/delete_post/${postId}`, {} as any);
  }
}
