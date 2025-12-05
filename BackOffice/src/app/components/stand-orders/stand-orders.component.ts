import { Component, ElementRef, Input, OnChanges, OnDestroy, OnInit, SimpleChanges, ViewChild } from '@angular/core';
import { Subscription, interval } from 'rxjs';
import { finalize } from 'rxjs/operators';
import {
    StandActiveOrdersDto,
    StandOrderDto,
    StandOrdersService
} from '../../services/stand-orders.service';
import { BrowserMultiFormatReader, IScannerControls } from '@zxing/browser';

@Component({
    selector: 'app-stand-orders',
    templateUrl: './stand-orders.component.html',
    styleUrls: ['./stand-orders.component.css']
})
/**
 * Presents the live board of ongoing and done orders, including status transitions and QR delivery validation.
 */
export class StandOrdersComponent implements OnChanges, OnDestroy, OnInit {
    @Input() standId: string | null = null;
    @ViewChild('scannerPreview') scannerPreview?: ElementRef<HTMLVideoElement>;

    ongoingOrders: StandOrderDto[] = [];
    doneOrders: StandOrderDto[] = [];
    loading = false;
    errorMessage: string | null = null;
    lastUpdatedAt: Date | null = null;
    currentTime: Date = new Date();

    modalVisible = false;
    selectedOrderForDelivery: StandOrderDto | null = null;
    deliverySubmitting = false;
    isScannerActive = false;
    scannerError: string | null = null;
    scannerMessage: string | null = null;
    scannerMessageType: 'success' | 'error' | null = null;
    scannerProcessing = false;

    private readonly updatingOrderIds = new Set<string>();
    private fetchSubscription?: Subscription;
    private timerSubscription?: Subscription;
    private scannerControls?: IScannerControls;
    private readonly codeReader = new BrowserMultiFormatReader();
    private lastScanValue: string | null = null;
    private lastScanAt = 0;
    private readonly uuidRegex =
        /^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[1-5][0-9a-fA-F]{3}-[89abAB][0-9a-fA-F]{3}-[0-9a-fA-F]{12}$/;

    constructor(private readonly standOrdersService: StandOrdersService) { }

    /** Starts the clock ticker used to show elapsed time per order. */
    ngOnInit(): void {
        this.timerSubscription = interval(1000).subscribe(() => {
            this.currentTime = new Date();
        });
    }

    /** Reacts to standId changes triggered by the parent page. */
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

    /** Tears down all subscriptions and hardware handles when the component is destroyed. */
    ngOnDestroy(): void {
        this.fetchSubscription?.unsubscribe();
        this.timerSubscription?.unsubscribe();
        this.stopScanner();
    }

    /** Calculates a human readable duration between the order placement and now. */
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

    /** Fetches the current list of ongoing and done orders for the selected stand. */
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

    /** Indicates whether a given order is currently being updated through the API. */
    isUpdating(orderId: string): boolean {
        return this.updatingOrderIds.has(orderId);
    }

    /** Moves an order from ONGOING to DONE when preparation finishes. */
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

    /** Provides a stable identifier for ngFor rendering. */
    trackByOrderId(_: number, order: StandOrderDto): string {
        return order.id;
    }

    /** Shows the pickup modal for the selected order awaiting delivery. */
    openDeliveryModal(order: StandOrderDto): void {
        this.selectedOrderForDelivery = order;
        this.modalVisible = true;
    }

    /**
     * Called when the operator or modal confirms the pickup code, marking the order as delivered.
     */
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

    /** Resets modal state when the dialog closes. */
    onDeliveryModalClosed(): void {
        this.modalVisible = false;
        this.selectedOrderForDelivery = null;
    }

    /** Toggles the QR scanner on and off for the delivery workflow. */
    async toggleScanner(): Promise<void> {
        if (this.isScannerActive) {
            this.stopScanner();
            return;
        }

        this.isScannerActive = true;
        this.scannerError = null;
        this.scannerMessage = null;
        this.scannerMessageType = null;
        await new Promise((resolve) => setTimeout(resolve, 0));
        await this.startScanner();
    }

    /** Stops the ZXing video stream and resets scanner flags. */
    stopScanner(): void {
        this.scannerControls?.stop();
        this.scannerControls = undefined;
        this.isScannerActive = false;
    }

    /** Clears all local state when the standId becomes invalid. */
    private resetState(): void {
        this.fetchSubscription?.unsubscribe();
        this.ongoingOrders = [];
        this.doneOrders = [];
        this.loading = false;
        this.errorMessage = null;
        this.lastUpdatedAt = null;
        this.stopScanner();
    }

    /** Sets up the ZXing reader and starts decoding from the default camera. */
    private async startScanner(): Promise<void> {
        if (!this.standId) {
            this.scannerError = 'Seleciona primeiro um Stand.';
            this.stopScanner();
            return;
        }

        if (!navigator?.mediaDevices?.getUserMedia) {
            this.scannerError = 'Este navegador não suporta acesso à câmara.';
            this.stopScanner();
            return;
        }

        if (!this.scannerPreview?.nativeElement) {
            this.scannerError = 'Não foi possível preparar a pré-visualização da câmara.';
            this.stopScanner();
            return;
        }

        try {
            this.scannerControls = await this.codeReader.decodeFromVideoDevice(
                undefined,
                this.scannerPreview.nativeElement,
                (result) => {
                    if (result) {
                        this.handleScanResult(result.getText());
                    }
                }
            );
        } catch (err) {
            console.error('Erro ao iniciar scanner', err);
            this.scannerError = 'Não foi possível iniciar a câmara. Verifica as permissões.';
            this.stopScanner();
        }
    }

    /** Normalizes and validates the QR result before attempting delivery confirmation. */
    private handleScanResult(rawValue: string | null | undefined): void {
        if (!rawValue || this.scannerProcessing) {
            return;
        }

        const value = rawValue.trim();
        if (!value) return;

        const now = Date.now();
        if (value === this.lastScanValue && now - this.lastScanAt < 3000) {
            return;
        }

        this.lastScanValue = value;
        this.lastScanAt = now;

        const separatorIndex = value.indexOf('.');
        if (separatorIndex <= 0 || separatorIndex === value.length - 1) {
            this.setScannerFeedback('QR Code inválido. Esperado orderId.pickupCode.', 'error');
            return;
        }

        const orderId = value.slice(0, separatorIndex);
        const pickupCode = value.slice(separatorIndex + 1);

        if (!this.uuidRegex.test(orderId)) {
            this.setScannerFeedback('O QR Code não contém um orderId válido.', 'error');
            return;
        }

        const matchingOrder = [...this.doneOrders, ...this.ongoingOrders].find((o) => o.id === orderId);

        if (!matchingOrder) {
            this.setScannerFeedback('Pedido não encontrado nesta lista.', 'error');
            return;
        }

        if (matchingOrder.pickupCode !== pickupCode) {
            this.setScannerFeedback('Código de levantamento não corresponde.', 'error');
            return;
        }

        if (matchingOrder.status !== 'DONE') {
            this.setScannerFeedback('Este pedido ainda não está pronto para entrega.', 'error');
            return;
        }

        this.deliverScannedOrder(matchingOrder);
    }

    /** Calls the backend to mark the scanned order as delivered. */
    private deliverScannedOrder(order: StandOrderDto): void {
        if (!this.standId) {
            this.setScannerFeedback('Stand inválido.', 'error');
            return;
        }

        this.scannerProcessing = true;

        this.standOrdersService
            .updateOrderStatus(this.standId, order.id, 'DELIVERED')
            .pipe(finalize(() => (this.scannerProcessing = false)))
            .subscribe({
                next: (updated) => {
                    this.doneOrders = this.doneOrders.filter((o) => o.id !== updated.id);
                    this.lastUpdatedAt = new Date();
                    this.setScannerFeedback(`Entrega do pedido ${updated.id} validada com sucesso.`, 'success');
                    this.stopScanner();
                },
                error: (err) => {
                    const backendMessage = err?.error?.message ?? err?.message;
                    this.setScannerFeedback(backendMessage || 'Falha ao confirmar a entrega.', 'error');
                }
            });
    }

    /** Updates the feedback banner displayed under the scanner viewport. */
    private setScannerFeedback(message: string, type: 'success' | 'error'): void {
        this.scannerMessage = message;
        this.scannerMessageType = type;
    }
}

