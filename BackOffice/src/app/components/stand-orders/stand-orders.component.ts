import { Component, Input, OnChanges, OnDestroy, SimpleChanges } from '@angular/core';
import { Subscription } from 'rxjs';
import { finalize } from 'rxjs/operators';
import {
    StandActiveOrdersDto,
    StandOrderDto,
    StandOrdersService
} from '../../services/stand-orders.service';

@Component({
    selector: 'app-stand-orders',
    templateUrl: './stand-orders.component.html',
    styleUrls: ['./stand-orders.component.css']
})
export class StandOrdersComponent implements OnChanges, OnDestroy {
    @Input() standId: string | null = null;

    ongoingOrders: StandOrderDto[] = [];
    doneOrders: StandOrderDto[] = [];
    loading = false;
    errorMessage: string | null = null;
    lastUpdatedAt: Date | null = null;

    private readonly updatingOrderIds = new Set<string>();
    private fetchSubscription?: Subscription;
    private readonly uuidRegex =
        /^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[1-5][0-9a-fA-F]{3}-[89abAB][0-9a-fA-F]{3}-[0-9a-fA-F]{12}$/;

    constructor(private readonly standOrdersService: StandOrdersService) { }

    ngOnChanges(changes: SimpleChanges): void {
        if ('standId' in changes) {
            const normalizedId = this.standId?.trim();
            if (!normalizedId) {
                this.resetState();
                return;
            }

            this.standId = normalizedId;

            if (!this.uuidRegex.test(normalizedId)) {
                this.errorMessage = 'O Stand ID tem de ser um UUID válido.';
                this.ongoingOrders = [];
                this.doneOrders = [];
                return;
            }

            this.loadOrders();
        }
    }

    ngOnDestroy(): void {
        this.fetchSubscription?.unsubscribe();
    }

    loadOrders(): void {
        if (!this.standId) {
            this.errorMessage = 'Seleciona primeiro um Stand ID.';
            return;
        }

        this.loading = true;
        this.errorMessage = null;
        this.fetchSubscription?.unsubscribe();

        this.fetchSubscription = this.standOrdersService
            .getActiveOrders(this.standId)
            .pipe(finalize(() => (this.loading = false)))
            .subscribe({
                next: (response: StandActiveOrdersDto) => {
                    this.ongoingOrders = [...(response.ongoing ?? [])];
                    this.doneOrders = [...(response.done ?? [])];
                    this.lastUpdatedAt = new Date();
                },
                error: (err) => {
                    const backendMessage = err?.error?.message ?? err?.message;
                    this.errorMessage = backendMessage || 'Falha ao carregar os pedidos.';
                    this.ongoingOrders = [];
                    this.doneOrders = [];
                }
            });
    }

    isUpdating(orderId: string): boolean {
        return this.updatingOrderIds.has(orderId);
    }

    markAsDone(order: StandOrderDto): void {
        if (!this.standId || order.status !== 'ONGOING' || this.isUpdating(order.id)) {
            return;
        }

        this.updatingOrderIds.add(order.id);

        this.standOrdersService
            .updateOrderStatus(this.standId, order.id, 'DONE')
            .pipe(finalize(() => this.updatingOrderIds.delete(order.id)))
            .subscribe({
                next: (updated) => {
                    this.ongoingOrders = this.ongoingOrders.filter((o) => o.id !== updated.id);
                    this.doneOrders = [updated, ...this.doneOrders];
                    this.lastUpdatedAt = new Date();
                },
                error: (err) => {
                    const backendMessage = err?.error?.message ?? err?.message;
                    this.errorMessage = backendMessage || 'Falha ao atualizar o pedido.';
                }
            });
    }

    trackByOrderId(_: number, order: StandOrderDto): string {
        return order.id;
    }

    private resetState(): void {
        this.fetchSubscription?.unsubscribe();
        this.ongoingOrders = [];
        this.doneOrders = [];
        this.loading = false;
        this.errorMessage = null;
        this.lastUpdatedAt = null;
    }
}
