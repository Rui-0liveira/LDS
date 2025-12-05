import { Component, OnDestroy, OnInit } from '@angular/core';
import { Subscription, filter } from 'rxjs';
import { AuthService } from '../../services/auth.service';
import { CurrentUser } from '../../models/user.model';

@Component({
    selector: 'app-stand-orders-page',
    templateUrl: './stand-orders-page.component.html',
    styleUrls: ['./stand-orders-page.component.css']
})
/** Container page that wires the authenticated stand to the orders board component. */
export class StandOrdersPageComponent implements OnDestroy, OnInit {
    activeStandId: string | null = null;
    standName: string | null = null;

    private sub?: Subscription;

    constructor(private readonly auth: AuthService) { }

    /** Loads the current stand user and stores its identifier for child components. */
    ngOnInit(): void {
        this.auth.loadCurrentUserIfTokenPresent();
        this.sub = this.auth.currentUser$
            .pipe(filter((u): u is CurrentUser => u !== null && u.userType === 'Stand'))
            .subscribe((user) => {
                this.standName = user.name;
                this.activeStandId = user.id;
            });
    }

    /** Cleans up subscriptions when the page is destroyed. */
    ngOnDestroy(): void {
        this.sub?.unsubscribe();
    }
}