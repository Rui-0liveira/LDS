import { Component, Input, OnChanges, OnDestroy, OnInit, SimpleChanges } from '@angular/core';
import { Subscription, interval } from 'rxjs';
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
export class StandOrdersComponent implements OnChanges, OnDestroy, OnInit {
    @Input() standId: string | null = null;

    ongoingOrders: StandOrderDto[] = [];
    doneOrders: StandOrderDto[] = [];
    loading = false;
    errorMessage: string | null = null;
    lastUpdatedAt: Date | null = null;
    currentTime: Date = new Date();
    
    modalVisible = false;
    selectedOrderForDelivery: StandOrderDto | null = null;
    deliverySubmitting = false;

    private readonly updatingOrderIds = new Set<string>();
    private fetchSubscription?: Subscription;
    private timerSubscription?: Subscription;
    private readonly uuidRegex =
        /^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[1-5][0-9a-fA-F]{3}-[89abAB][0-9a-fA-F]{3}-[0-9a-fA-F]{12}$/;

    constructor(private readonly standOrdersService: StandOrdersService) { }

    ngOnInit(): void {
        // Update currentTime every second for timer display
        this.timerSubscription = interval(1000).subscribe(() => {
            this.currentTime = new Date();
        });
    }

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
        this.timerSubscription?.unsubscribe();
    }

    getElapsedTime(placedAt: string): string {
        const orderTime = new Date(placedAt).getTime();
        const currentTimeMs = this.currentTime.getTime();
        const elapsedMs = currentTimeMs - orderTime;

        if (elapsedMs < 0) return '0m 0s';

        const totalSeconds = Math.floor(elapsedMs / 1000);
        const minutes = Math.floor(totalSeconds / 60);
        const seconds = totalSeconds % 60;

        if (minutes === 0) return `${seconds}s`;
        return `${minutes}m ${seconds}s`;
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

    openDeliveryModal(order: StandOrderDto): void {
        this.selectedOrderForDelivery = order;
        this.modalVisible = true;
    }

    onDeliveryConfirmed(orderId: string): void {
        if (!this.standId || !this.selectedOrderForDelivery) {
            return;
        }

        this.deliverySubmitting = true;

        this.standOrdersService
            .updateOrderStatus(this.standId, orderId, 'DELIVERED')
            .pipe(finalize(() => (this.deliverySubmitting = false)))
            .subscribe({
                next: (updated) => {
                    this.doneOrders = this.doneOrders.filter((o) => o.id !== updated.id);
                    this.modalVisible = false;
                    this.selectedOrderForDelivery = null;
                    this.lastUpdatedAt = new Date();
                },
                error: (err) => {
                    const backendMessage = err?.error?.message ?? err?.message;
                    this.errorMessage = backendMessage || 'Falha ao marcar como entregue.';
                }
            });
    }

    onDeliveryModalClosed(): void {
        this.modalVisible = false;
        this.selectedOrderForDelivery = null;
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
