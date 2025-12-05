import { Component } from '@angular/core';
import { DomSanitizer, SafeHtml } from '@angular/platform-browser';

interface NavItem {
  route: string;
  label: string;
  icon: SafeHtml;
}

@Component({
  selector: 'app-sidebar',
  templateUrl: './sidebar.component.html',
  styleUrls: ['./sidebar.component.css']
})
/** Presents the vertical navigation and sanitizes embedded SVG icons. */
export class SidebarComponent {
  readonly items: NavItem[];

  constructor(private sanitizer: DomSanitizer) {
    this.items = [
      {
        route: '/stand-menu',
        label: 'Menu',
        icon: this.svg(`
          <svg viewBox="0 0 24 24" width="20" height="20" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
            <path d="M3 6h18"></path>
            <path d="M3 12h18"></path>
            <path d="M3 18h18"></path>
          </svg>
        `)
      },
      {
        route: '/stand-orders',
        label: 'Pedidos',
        icon: this.svg(`
          <svg viewBox="0 0 24 24" width="20" height="20" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
            <path d="M21 10h-6l-2-3H9L7 10H3"></path>
            <circle cx="10" cy="20" r="1"></circle>
            <circle cx="18" cy="20" r="1"></circle>
          </svg>
        `)
      },
      {
        route: '/stand-posts',
        label: 'Publicações',
        icon: this.svg(`
          <svg viewBox="0 0 24 24" width="20" height="20" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
            <rect x="3" y="3" width="18" height="14" rx="2"></rect>
            <path d="M7 21h10"></path>
          </svg>
        `)
      },
      {
        route: '/stand-reports',
        label: 'Relatórios',
        icon: this.svg(`
          <svg viewBox="0 0 24 24" width="20" height="20" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
            <path d="M3 3v18h18"></path>
            <path d="M7 14l3-3 4 4 5-5"></path>
          </svg>
        `)
      },
      {
        route: '/stand-profile',
        label: 'Perfil',
        icon: this.svg(`
          <svg viewBox="0 0 24 24" width="20" height="20" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
            <path d="M20 21v-2a4 4 0 0 0-4-4H8a4 4 0 0 0-4 4v2"></path>
            <circle cx="12" cy="7" r="4"></circle>
          </svg>
        `)
      }
    ];
  }

  /** Sanitizes inline SVG markup so it can be injected into the template. */
  private svg(markup: string): SafeHtml {
    return this.sanitizer.bypassSecurityTrustHtml(markup.trim());
  }
}
