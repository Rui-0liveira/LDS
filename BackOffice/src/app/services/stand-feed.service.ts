import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { StandFeedPost, CreateFeedPostDto } from '../models/stand-feed.model';
import { environment } from '../../environments/environment';

@Injectable({ providedIn: 'root' })
/** Provides CRUD helpers for the public feed associated with a stand. */
export class StandFeedService {
  private base = `${environment.apiBaseUrl}/stands`;

  constructor(private http: HttpClient) { }

  /**
   * Retrieves all feed posts for the provided stand ordered by backend defaults.
   * @param standId Unique identifier of the stand owner.
   */
  getFeed(standId: string): Observable<StandFeedPost[]> {
    return this.http.get<StandFeedPost[]>(`${this.base}/view_feed/${standId}`);
  }

  /**
   * Creates a new feed post for the stand.
   * @param standId Stand that owns the feed.
   * @param text Body of the post.
   */
  createPost(standId: string, text: string): Observable<StandFeedPost> {
    const dto: CreateFeedPostDto = { text };
    return this.http.post<StandFeedPost>(`${this.base}/${standId}/make_post`, dto);
  }

  /**
   * Updates a previously created feed post.
   * @param standId Stand that owns the post.
   * @param postId Identifier of the post to edit.
   * @param text New content for the post.
   */
  editPost(standId: string, postId: string, text: string): Observable<StandFeedPost> {
    const dto: CreateFeedPostDto = { text };
    return this.http.post<StandFeedPost>(`${this.base}/${standId}/edit_post/${postId}`, dto);
  }

  /**
   * Soft deletes a feed post on behalf of the stand.
   * @param standId Stand owner.
   * @param postId Post to delete.
   */
  deletePost(standId: string, postId: string): Observable<void> {
    return this.http.post<void>(`${this.base}/${standId}/delete_post/${postId}`, {} as any);
  }
}
