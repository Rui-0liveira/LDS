import { Component, OnDestroy, OnInit } from '@angular/core';
import { StandFeedService } from '../../services/stand-feed.service';
import { StandFeedPost } from '../../models/stand-feed.model';
import { AuthService } from '../../services/auth.service';
import { filter, Subscription } from 'rxjs';

@Component({
  selector: 'app-stand-posts-page',
  templateUrl: './stand-posts-page.component.html',
  styleUrls: ['./stand-posts-page.component.css']
})
/** Manages the stand social feed, including CRUD operations and composer modal. */
export class StandPostsPageComponent implements OnInit, OnDestroy {
  activeStandId: string | null = null;
  standName: string | null = null;
  loading = false;
  errorMessage: string | null = null;
  posts: StandFeedPost[] = [];

  modalVisible = false;
  modalText = '';
  submitting = false;

  editingPostId: string | null = null;
  editingSubmitting = false;

  private sub: Subscription | null = null;

  constructor(private auth: AuthService, private feed: StandFeedService) { }

  /** Loads the current stand context and immediately fetches the feed. */
  ngOnInit(): void {
    this.auth.loadCurrentUserIfTokenPresent();
    this.sub = this.auth.currentUser$.pipe(filter(u => u !== null && u.userType === 'Stand')).subscribe(user => {
      this.activeStandId = user!.id;
      this.standName = user!.name;
      this.loadFeed();
    });
  }

  /** Unsubscribes from auth stream on destroy. */
  ngOnDestroy(): void {
    this.sub?.unsubscribe();
  }

  /** Refreshes the list of posts for the active stand. */
  loadFeed(): void {
    if (!this.activeStandId) return;
    this.loading = true;
    this.errorMessage = null;
    this.feed.getFeed(this.activeStandId).subscribe({
      next: data => {
        this.posts = (data || []).sort((a, b) => new Date(b.createdAt).getTime() - new Date(a.createdAt).getTime());
        this.loading = false;
      },
      error: err => {
        this.errorMessage = err?.error?.message ?? 'Falha a carregar as publicações.';
        this.loading = false;
      }
    });
  }

  /** Returns true when the composer contains non-empty content. */
  canSubmit(): boolean {
    return !!((this.modalText || '').trim());
  }

  /** Opens the composer modal in creation mode. */
  openModal(): void {
    this.modalVisible = true;
    this.modalText = '';
    this.editingPostId = null;
    this.errorMessage = null;
  }

  /** Closes the composer modal without persisting changes. */
  closeModal(): void {
    this.modalVisible = false;
    this.modalText = '';
    this.editingPostId = null;
  }

  /** Creates a new post or updates the selected one depending on modal state. */
  publish(): void {
    if (!this.canSubmit() || !this.activeStandId) return;
    this.submitting = true;
    const payloadText = (this.modalText || '').trim();

    if (this.editingPostId) {
      this.feed.editPost(this.activeStandId, this.editingPostId, payloadText).subscribe({
        next: updated => {
          const updatedPost = updated?.createdAt ? updated : { id: this.editingPostId, text: payloadText, createdAt: new Date().toISOString() } as StandFeedPost;
          this.posts = this.posts.map(p => p.id === this.editingPostId ? updatedPost : p);
          this.submitting = false;
          this.closeModal();
        },
        error: err => {
          this.errorMessage = err?.error?.message ?? 'Falha ao editar.';
          this.submitting = false;
        }
      });
    } else {
      this.feed.createPost(this.activeStandId, payloadText).subscribe({
        next: created => {
          const post = created?.createdAt ? created : { text: payloadText, createdAt: new Date().toISOString() } as StandFeedPost;
          this.posts = [post, ...this.posts];
          this.submitting = false;
          this.closeModal();
        },
        error: err => {
          this.errorMessage = err?.error?.message ?? 'Falha ao publicar.';
          this.submitting = false;
        }
      });
    }
  }

  /** Opens the composer pre-filled with the selected post for editing. */
  openEditModal(post: StandFeedPost): void {
    if (!post || !post.id) return;
    this.editingPostId = post.id;
    this.modalText = post.text || '';
    this.modalVisible = true;
    this.errorMessage = null;
  }


}
