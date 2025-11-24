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
export class StandPostsPageComponent implements OnInit, OnDestroy {
  activeStandId: string | null = null;
  standName: string | null = null;
  loading = false;
  errorMessage: string | null = null;
  posts: StandFeedPost[] = [];

  // modal/composer state
  modalVisible = false;
  modalTitle = '';
  modalText = '';
  submitting = false;

  // editing state (modal-based)
  editingPostId: string | null = null;
  editingSubmitting = false;

  private sub: Subscription | null = null;

  constructor(private auth: AuthService, private feed: StandFeedService) { }

  ngOnInit(): void {
    this.auth.loadCurrentUserIfTokenPresent();
    this.sub = this.auth.currentUser$.pipe(filter(u => u !== null && u.userType === 'Stand')).subscribe(user => {
      this.activeStandId = user!.id;
      this.standName = user!.name;
      this.loadFeed();
    });
  }

  ngOnDestroy(): void {
    this.sub?.unsubscribe();
  }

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

  canSubmit(): boolean {
    return !!((this.modalTitle || '').trim() || (this.modalText || '').trim());
  }

  openModal(): void {
    this.modalVisible = true;
    this.modalTitle = '';
    this.modalText = '';
    this.editingPostId = null;
    this.errorMessage = null;
  }

  closeModal(): void {
    this.modalVisible = false;
    this.modalTitle = '';
    this.modalText = '';
    this.editingPostId = null;
  }

  publish(): void {
    if (!this.canSubmit() || !this.activeStandId) return;
    this.submitting = true;
    const title = (this.modalTitle || '').trim();
    const textBody = (this.modalText || '').trim();
    const payloadText = title ? `${title}\n\n${textBody}` : textBody;

    if (this.editingPostId) {
      // edit existing post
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
      // create new post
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

  // Open modal to edit an existing post
  openEditModal(post: StandFeedPost): void {
    if (!post || !post.id) return;
    const parsed = this.parseTitleBody(post.text || '');
    this.editingPostId = post.id;
    this.modalTitle = parsed.title;
    this.modalText = parsed.body;
    this.modalVisible = true;
    this.errorMessage = null;
  }

  // Helpers to parse combined text into title/body
  private parseTitleBody(text: string): { title: string; body: string } {
    if (!text) return { title: '', body: '' };
    // Prefer double-newline as separator (used when creating posts)
    const parts = text.split(/\r?\n\r?\n/);
    if (parts.length > 1) {
      const title = parts[0];
      const body = parts.slice(1).join('\n\n');
      return { title, body };
    }
    // Fallback: if single newline present, first line is title
    if (text.includes('\n')) {
      const lines = text.split(/\r?\n/);
      const title = lines[0];
      const body = lines.slice(1).join('\n');
      return { title, body };
    }
    // No separators: no title, all text is body
    return { title: '', body: text };
  }

  // Helper accessors for template
  getPostTitle(post: StandFeedPost): string {
    return this.parseTitleBody(post.text || '').title;
  }

  getPostBody(post: StandFeedPost): string {
    return this.parseTitleBody(post.text || '').body || (this.parseTitleBody(post.text || '').title ? '' : post.text || '');
  }


}
