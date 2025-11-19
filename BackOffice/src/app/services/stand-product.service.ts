import {Injectable, inject} from '@angular/core';
import {HttpClient} from '@angular/common/http';
import {Observable, map} from 'rxjs';
import {environment} from '../../environments/environment';
import {StandProductDto, ProductDetailsDto, ProductUpdateDto} from '../models/stand-product.model';

@Injectable({
    providedIn: 'root'
})
export class StandProductService{
    [x: string]: any;
    private readonly http = inject(HttpClient);

    private readonly baseUrl = `${environment.apiBaseUrl}/stands`;

    getStandMenu(standId: string): Observable<StandProductDto[]>{
        return this.http.get<StandProductDto[]>(`${this.baseUrl}/${standId}/view_stand_menu`);
    }

    toggleProductStatus(standId: string, productId: string): Observable<StandProductDto>{
        return this.http.put<StandProductDto>(`${this.baseUrl}/${standId}/change_product_status/${productId}`, null);
    }

    createProduct(standId: string, dto: { name: string; description: string; price: number; productType: string; }): Observable<StandProductDto>{
        return this.http.post<StandProductDto>(`${this.baseUrl}/${standId}/create_product`, dto);
    }

    getProductDetails(standId: string, productId: string): Observable<ProductDetailsDto | null> {
        return this.http.get<ProductDetailsDto[]>(`${this.baseUrl}/${standId}/view_product/${productId}`).pipe(map(lista => {return lista.length > 0 ? lista[0] : null;}));
    }

    updateProduct(standId: string, productId: string, dto: ProductUpdateDto): Observable<ProductDetailsDto> {
        return this.http.put<ProductDetailsDto>(`${this.baseUrl}/${standId}/update_product_info/${productId}`, dto);
    }
}