import { Component, OnInit, OnDestroy } from '@angular/core';
import { AuthService } from './services/auth.service';
import { Router, NavigationEnd } from '@angular/router';
import { Subscription, filter } from 'rxjs';

@Component({
  selector: 'app-root',
  templateUrl: './app.component.html',
  styleUrls: ['./app.component.css']
})
export class AppComponent implements OnInit, OnDestroy {
  showSidebar = true;
  private sub?: Subscription;

  constructor(private auth: AuthService, private router: Router) { }

  ngOnInit(): void {
    this.auth.loadCurrentUserIfTokenPresent();

    // Check initial URL
    this.updateSidebarVisibility();

    // hide sidebar on login page
    this.sub = this.router.events.pipe(filter(e => e instanceof NavigationEnd)).subscribe(() => {
      this.updateSidebarVisibility();
    });
  }

  private updateSidebarVisibility(): void {
    const url = this.router.url || '';
    this.showSidebar = !url.includes('/login');
  }

  ngOnDestroy(): void {
    this.sub?.unsubscribe();
  }
}
