import { Component, OnDestroy, OnInit } from '@angular/core';
import { Subscription, filter } from 'rxjs';
import { AuthService } from '../../services/auth.service';
import { CurrentUser } from '../../models/user.model';

const STORAGE_KEY = 'standOrders:lastStandId';

@Component({
    selector: 'app-stand-orders-page',
    templateUrl: './stand-orders-page.component.html',
    styleUrls: ['./stand-orders-page.component.css']
})
export class StandOrdersPageComponent implements OnDestroy, OnInit {
    activeStandId: string | null = null;
    standName: string | null = null;
    standIdInput = '';

    private sub?: Subscription;

    constructor(private readonly auth: AuthService) { }

    ngOnInit(): void {
        const persistedId = localStorage.getItem(STORAGE_KEY);
        if (persistedId) {
            this.activeStandId = persistedId;
            this.standIdInput = persistedId;
        }

        this.auth.loadCurrentUserIfTokenPresent();
        this.sub = this.auth.currentUser$
            .pipe(filter((u): u is CurrentUser => u !== null && u.userType === 'Stand'))
            .subscribe((user) => {
                this.standName = user.name;
                if (!this.activeStandId) {
                    this.setActiveStand(user.id, false);
                }
            });
    }

    ngOnDestroy(): void {
        this.sub?.unsubscribe();
    }

    onSubmit(): void {
        const normalized = this.standIdInput.trim();
        if (!normalized) {
            return;
        }

        this.setActiveStand(normalized);
    }

    clearStand(): void {
        this.activeStandId = null;
        this.standIdInput = '';
        localStorage.removeItem(STORAGE_KEY);
    }

    private setActiveStand(standId: string, persist: boolean = true): void {
        this.activeStandId = standId;
        this.standIdInput = standId;
        if (persist) {
            localStorage.setItem(STORAGE_KEY, standId);
        }
    }
}