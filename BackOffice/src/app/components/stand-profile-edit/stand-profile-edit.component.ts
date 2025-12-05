import { Component, OnInit, OnDestroy, inject } from '@angular/core';
import { Router } from '@angular/router';
import { Subscription, filter } from 'rxjs';
import { AuthService } from '../../services/auth.service';
import { StandProfileService } from '../../services/stand-profile.service';
import { CurrentUser, StandUser } from '../../models/user.model';

@Component({
  selector: 'app-stand-profile-edit',
  templateUrl: './stand-profile-edit.component.html',
  styleUrls: ['./stand-profile-edit.component.css']
})
/** Allows stand operators to manage their details and availability. */
export class StandProfileEditComponent implements OnInit, OnDestroy {
  private readonly auth = inject(AuthService);
  private readonly profileService = inject(StandProfileService);
  private readonly router = inject(Router);

  standId: string | null = null;
  name = '';
  email = '';
  password = '';
  standType = 'FOOD_TRUCK';
  standStatus = 'CLOSED';

  submitting = false;
  togglingStatus = false;
  errorMessage: string | null = null;
  successMessage: string | null = null;
  fieldErrors: Record<string, string[]> | null = null;

  standTypes = ['FOOD_TRUCK', 'DRINKING_STAND', 'OTHER'];
  standStatuses = ['OPEN', 'CLOSED'];

  private authSub?: Subscription;

  /** Loads the stand data from the authenticated user and hydrates the form. */
  ngOnInit(): void {
    this.auth.loadCurrentUserIfTokenPresent();

    this.authSub = this.auth.currentUser$
      .pipe(filter((u): u is CurrentUser => u !== null && u.userType === 'Stand'))
      .subscribe((user) => {
        const standUser = user as StandUser;
        this.standId = standUser.id;
        this.name = standUser.name || '';
        this.email = standUser.email || '';
        this.standType = standUser.standType || this.standType;
        this.standStatus = standUser.standStatus || 'CLOSED';
      });
  }

  /** Cancels the subscription to AuthService when the component unloads. */
  ngOnDestroy(): void {
    this.authSub?.unsubscribe();
  }

  /** Sends the edited profile fields to the backend. */
  submit(): void {
    if (!this.standId) return;
    if (!this.name) return;

    const dto: any = {
      name: this.name,
      email: null,
      type: this.standType
    };

    if (this.password && this.password.trim()) {
      dto.password = this.password;
    }

    this.submitting = true;
    this.errorMessage = null;
    this.fieldErrors = null;
    this.successMessage = null;

    this.profileService.updateProfile(this.standId, dto).subscribe({
      next: () => {
        this.submitting = false;
        this.password = '';
        this.successMessage = 'Dados atualizados com sucesso!';
        setTimeout(() => this.successMessage = null, 3000);
      },
      error: (err) => {
        this.submitting = false;
        console.error('Erro ao atualizar perfil:', err);

        if (err?.status === 400 && err?.error && err.error.errors) {
          this.fieldErrors = err.error.errors as Record<string, string[]>;
          const firstKey = Object.keys(this.fieldErrors)[0];
          this.errorMessage = this.fieldErrors[firstKey]?.[0] ?? 'Erro de validação.';
          return;
        }

        if (err?.error && typeof err.error === 'string') {
          this.errorMessage = err.error;
        } else if (err?.error?.message) {
          this.errorMessage = err.error.message;
        } else if (err?.message) {
          this.errorMessage = err.message;
        } else {
          this.errorMessage = `Erro ao atualizar dados (status=${err?.status ?? '??'})`;
        }
      }
    });
  }

  /** Switches the stand OPEN/CLOSED status via the profile service. */
  toggleStatus(): void {
    if (!this.standId) return;

    const newStatus = this.standStatus === 'OPEN' ? 'CLOSED' : 'OPEN';

    this.togglingStatus = true;
    this.profileService.toggleStandStatus(this.standId, newStatus).subscribe({
      next: () => {
        this.togglingStatus = false;
        this.standStatus = newStatus;
        this.successMessage = `Stand ${newStatus === 'OPEN' ? 'aberto' : 'fechado'} com sucesso!`;
        setTimeout(() => this.successMessage = null, 3000);
      },
      error: (err) => {
        this.togglingStatus = false;
        console.error('Erro ao mudar status do stand:', err);
        this.errorMessage = err?.error?.message || `Erro ao ${newStatus === 'OPEN' ? 'abrir' : 'fechar'} o stand.`;
      }
    });
  }

  objectKeys = Object.keys;

  /** Logs out the user and returns to the login route. */
  logout(): void {
    this.auth.logout();
    this.router.navigate(['/login']);
  }
}
