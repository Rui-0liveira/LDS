import { Component, Input, Output, EventEmitter } from '@angular/core';

@Component({
  selector: 'app-pickup-code-modal',
  templateUrl: './pickup-code-modal.component.html',
  styleUrls: ['./pickup-code-modal.component.css']
})
export class PickupCodeModalComponent {
  @Input() orderId: string | null = null;
  @Input() correctCode: string = '';
  @Input() isSubmitting = false;
  @Output() confirmed = new EventEmitter<string>();
  @Output() closed = new EventEmitter<void>();

  enteredCode: string = '';
  errorMessage: string = '';

  onSubmit(): void {
    if (!this.enteredCode.trim()) {
      this.errorMessage = 'Por favor, insere o código de pickup.';
      return;
    }

    if (this.enteredCode.trim() !== this.correctCode) {
      this.errorMessage = 'Código de pickup incorreto.';
      this.enteredCode = '';
      return;
    }

    this.confirmed.emit(this.orderId || '');
  }

  onClose(): void {
    this.enteredCode = '';
    this.errorMessage = '';
    this.closed.emit();
  }

  onBackdropClick(event: MouseEvent): void {
    if (event.target === event.currentTarget) {
      this.onClose();
    }
  }
}
