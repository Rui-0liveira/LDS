import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';

export type OrderStatus = 'ONGOING' | 'DONE' | 'DELIVERED' | 'CANCELED';

export interface StandOrderItemDto {
    productId: string;
    productName: string | null;
    quantity: number;
    lineTotal: number;
}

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

export interface StandActiveOrdersDto {
    ongoing: StandOrderDto[];
    done: StandOrderDto[];
}

@Injectable({ providedIn: 'root' })
export class StandOrdersService {
    private readonly http = inject(HttpClient);
    private readonly baseUrl = `${environment.apiBaseUrl}/stands`;

    getActiveOrders(standId: string): Observable<StandActiveOrdersDto> {
        return this.http.get<StandActiveOrdersDto>(`${this.baseUrl}/${standId}/active_orders`);
    }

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
