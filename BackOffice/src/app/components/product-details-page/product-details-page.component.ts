import { Component, OnInit } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { switchMap, filter } from 'rxjs/operators';
import { StandProductService } from '../../services/stand-product.service';
import { AuthService } from '../../services/auth.service';
import { ProductDetailsDto, ProductUpdateDto } from 'src/app/models/stand-product.model';

@Component({
    selector: 'app-product-details-page',
    templateUrl: './product-details-page.component.html',
    styleUrls: ['./product-details-page.component.css']
})
/** Displays and edits a single product within the stand menu. */
export class ProductDetailsPageComponent implements OnInit {

    form: ProductUpdateDto = { name: '', description: '', price: 0, productType: 'FOOD' };

    productId: string | null = null;
    productDetails: ProductDetailsDto | null = null;
    loading = true;
    error: string | null = null;
    editMode: boolean = false;
    submitting: boolean = false;
    activeStandId: string | null = null;
    productTypes = ['FOOD', 'DRINK', 'ALCOHOL', 'OTHER'];

    constructor(
        private route: ActivatedRoute,
        private router: Router,
        private productService: StandProductService,
        private authService: AuthService
    ) { }

    /** Resolves route params, loads stand context and fetches the product details. */
    ngOnInit(): void {
        this.authService.currentUser$.pipe(
            filter(u => u !== null && u.userType === 'Stand'),
            switchMap(user => {
                this.activeStandId = user!.id;

                const standId = this.activeStandId;
                this.productId = this.route.snapshot.paramMap.get('id');

                if (!this.productId) {
                    throw new Error('ID do produto em falta na rota.');
                }

                return this.productService.getProductDetails(standId, this.productId);
            })
        ).subscribe({
            next: (data) => {
                this.productDetails = data;
                this.loading = false;

                if (data) {
                    this.form = {
                        name: data.name,
                        description: data.description,
                        price: data.price,
                        productType: data.productType
                    };
                } else {
                    this.error = 'Produto não encontrado.';
                }
            },
            error: (err) => {
                this.error = 'Erro ao carregar os detalhes do produto.';
                this.loading = false;
                console.error(err);
            }
        });
    }

    /** Enables editing of form fields. */
    enterEditMode(): void {
        this.editMode = true;
    }

    /** Restores the last persisted product state and exits edit mode. */
    cancelEdit(): void {
        this.editMode = false;
        if (this.productDetails) {
            this.form = {
                name: this.productDetails.name,
                description: this.productDetails.description,
                price: this.productDetails.price,
                productType: this.productDetails.productType
            };
        }
    }

    /** Saves the edited fields by calling the update endpoint. */
    submitUpdate(): void {
        if (!this.productId || !this.activeStandId || this.submitting) return;

        this.submitting = true;
        this.error = null;

        this.productService.updateProduct(
            this.activeStandId,
            this.productId,
            this.form
        ).subscribe({
            next: (updatedProduct) => {
                this.submitting = false;
                this.editMode = false;
                this.productDetails = updatedProduct;
            },
            error: (err) => {
                this.submitting = false;
                this.error = err?.error?.message || 'Erro ao guardar alterações. Tenta novamente.';
                console.error(err);
            }
        });
    }

    /** Navigates back to the menu list page. */
    goBack(): void {
        this.router.navigate(['/stand-menu']);
    }
}