import { Component, OnInit } from '@angular/core';

@Component({
    selector: 'app-stand-orders-page',
    templateUrl: './stand-orders-page.component.html',
    styleUrls: ['./stand-orders-page.component.css']
})
export class StandOrdersPageComponent implements OnInit {
    standIdInput = '';
    activeStandId: string | null = null;
    private readonly storageKey = 'bo.activeStandId';

    ngOnInit(): void {
        const savedStand = localStorage.getItem(this.storageKey);
        if (savedStand) {
            this.standIdInput = savedStand;
            this.activeStandId = savedStand;
        }
    }

    applyStandId(event?: Event): void {
        event?.preventDefault();
        const normalized = this.standIdInput.trim();
        this.activeStandId = normalized || null;

        if (normalized) {
            localStorage.setItem(this.storageKey, normalized);
        } else {
            localStorage.removeItem(this.storageKey);
        }
    }

    clearStandId(): void {
        this.standIdInput = '';
        this.activeStandId = null;
        localStorage.removeItem(this.storageKey);
    }
}
