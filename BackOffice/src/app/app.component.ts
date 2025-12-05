import { Component, OnInit, OnDestroy } from '@angular/core';
import { AuthService } from './services/auth.service';
import { Router, NavigationEnd } from '@angular/router';
import { Subscription, filter } from 'rxjs';

@Component({
  selector: 'app-root',
  templateUrl: './app.component.html',
  styleUrls: ['./app.component.css']
})
/** Root shell responsible for showing the sidebar and loading the current user. */
export class AppComponent implements OnInit, OnDestroy {
  showSidebar = true;
  private sub?: Subscription;

  constructor(private auth: AuthService, private router: Router) { }

  /** Initializes the session context and watches navigation events to toggle the sidebar. */
  ngOnInit(): void {
    this.auth.loadCurrentUserIfTokenPresent();

    this.updateSidebarVisibility();

    this.sub = this.router.events.pipe(filter(e => e instanceof NavigationEnd)).subscribe(() => {
      this.updateSidebarVisibility();
    });
  }

  /** Hides the sidebar when the login route is active. */
  private updateSidebarVisibility(): void {
    const url = this.router.url || '';
    this.showSidebar = !url.includes('/login');
  }

  /** Tears down subscriptions created during component initialization. */
  ngOnDestroy(): void {
    this.sub?.unsubscribe();
  }
}
