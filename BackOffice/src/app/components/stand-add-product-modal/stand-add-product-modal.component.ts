import { Component, EventEmitter, Input, Output } from '@angular/core';
import { StandProductService } from '../../services/stand-product.service';

interface ProductCreateDto {
  name: string;
  description: string;
  price: number;
  productType: string;
}

@Component({
  selector: 'app-stand-add-product-modal',
  templateUrl: './stand-add-product-modal.component.html',
  styleUrls: ['./stand-add-product-modal.component.css']
})
/** Modal dialog that collects the fields required to add a new stand product. */
export class StandAddProductModalComponent {
  @Input() standId: string | null = null;
  @Output() created = new EventEmitter<void>();
  @Output() closed = new EventEmitter<void>();

  name = '';
  description = '';
  price: number | null = null;
  productType = 'FOOD';

  submitting = false;
  errorMessage: string | null = null;

  productTypes = [
    'FOOD',
    'DRINK',
    'ALCOHOL',
    'OTHER'
  ];

  constructor(private readonly productService: StandProductService) { }

  /** Emits the close event so the parent can hide the modal. */
  close(): void {
    this.closed.emit();
  }

  /** Validates the form and sends the creation request to the backend. */
  submit(): void {
    if (!this.standId) return;
    if (!this.name || !this.description || this.price === null) return;

    const dto: ProductCreateDto = {
      name: this.name,
      description: this.description,
      price: this.price,
      productType: this.productType
    };

    this.submitting = true;
    this.errorMessage = null;
    this.productService.createProduct(this.standId, dto).subscribe({
      next: () => {
        this.submitting = false;
        this.created.emit();
      },
      error: (err) => {
        this.submitting = false;
        this.errorMessage = err?.error?.message || 'Erro ao criar produto. Tenta novamente.';
      }
    });
  }
}
