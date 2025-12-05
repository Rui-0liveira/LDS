import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';

/** Enumerates all possible order statuses surfaced to the stand backoffice. */
export type OrderStatus = 'ONGOING' | 'DONE' | 'DELIVERED' | 'CANCELED';

/** Represents a single item within an order displayed to a stand. */
export interface StandOrderItemDto {
    productId: string;
    productName: string | null;
    quantity: number;
    lineTotal: number;
}

/** Minimal order representation with queue, client and pickup metadata. */
export interface StandOrderDto {
    id: string;
    status: OrderStatus;
    placedAt: string;
    totalAmount: number;
    pickupCode: string;
    queuePosition?: number | null;
    etaMinutes?: number | null;
    clientName?: string | null;
    items: StandOrderItemDto[];
}

/** Separates ongoing orders from the done queue. */
export interface StandActiveOrdersDto {
    ongoing: StandOrderDto[];
    done: StandOrderDto[];
}

@Injectable({ providedIn: 'root' })
/** API client used by stands to read and update their order state machine. */
export class StandOrdersService {
    private readonly http = inject(HttpClient);
    private readonly baseUrl = `${environment.apiBaseUrl}/stands`;

    /**
     * Retrieves all active orders grouped by status.
     * @param standId Stand whose orders will be queried.
     */
    getActiveOrders(standId: string): Observable<StandActiveOrdersDto> {
        return this.http.get<StandActiveOrdersDto>(`${this.baseUrl}/${standId}/active_orders`);
    }

    /**
     * Updates the status of a given order.
     * @param standId Stand owning the order.
     * @param orderId Identifier of the order to update.
     * @param status New status to set.
     */
    updateOrderStatus(
        standId: string,
        orderId: string,
        status: OrderStatus
    ): Observable<StandOrderDto> {
        return this.http.post<StandOrderDto>(
            `${this.baseUrl}/${standId}/change_status/${orderId}`,
            { status }
        );
    }
}
