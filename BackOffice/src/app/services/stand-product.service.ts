import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, map } from 'rxjs';
import { environment } from '../../environments/environment';
import { StandProductDto, ProductDetailsDto, ProductUpdateDto } from '../models/stand-product.model';

@Injectable({
    providedIn: 'root'
})
/** Handles CRUD operations for stand menu products. */
export class StandProductService {
    [x: string]: any;
    private readonly http = inject(HttpClient);

    private readonly baseUrl = `${environment.apiBaseUrl}/stands`;

    /**
     * Fetches the full menu for the supplied stand.
     * @param standId Stand whose menu will be retrieved.
     */
    getStandMenu(standId: string): Observable<StandProductDto[]> {
        return this.http.get<StandProductDto[]>(`${this.baseUrl}/${standId}/view_stand_menu`);
    }

    /**
     * Toggles the availability of a product.
     * @param standId Stand identifier.
     * @param productId Product to be toggled.
     */
    toggleProductStatus(standId: string, productId: string): Observable<StandProductDto> {
        return this.http.put<StandProductDto>(`${this.baseUrl}/${standId}/change_product_status/${productId}`, null);
    }

    /**
     * Creates a new product tied to the stand menu.
     * @param standId Stand that owns the new product.
     * @param dto Payload describing the product fields.
     */
    createProduct(standId: string, dto: { name: string; description: string; price: number; productType: string; }): Observable<StandProductDto> {
        return this.http.post<StandProductDto>(`${this.baseUrl}/${standId}/create_product`, dto);
    }

    /**
     * Retrieves details for a specific product, returning null when the backend responds empty.
     * @param standId Stand owner.
     * @param productId Product identifier.
     */
    getProductDetails(standId: string, productId: string): Observable<ProductDetailsDto | null> {
        return this.http.get<ProductDetailsDto[]>(`${this.baseUrl}/${standId}/view_product/${productId}`).pipe(map(lista => { return lista.length > 0 ? lista[0] : null; }));
    }

    /**
     * Persists updates to an existing product.
     * @param standId Stand owner of the product.
     * @param productId Product identifier.
     * @param dto Updated data transfer object.
     */
    updateProduct(standId: string, productId: string, dto: ProductUpdateDto): Observable<ProductDetailsDto> {
        return this.http.put<ProductDetailsDto>(`${this.baseUrl}/${standId}/update_product_info/${productId}`, dto);
    }
}