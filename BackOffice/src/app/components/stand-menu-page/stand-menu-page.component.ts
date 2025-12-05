import { Component, OnDestroy, OnInit } from '@angular/core';
import { Subscription, filter } from 'rxjs';
import { AuthService } from '../../services/auth.service';
import { CurrentUser } from '../../models/user.model';
import { StandProductDto } from '../../models/stand-product.model';
import { StandProductService } from '../../services/stand-product.service';
import { Router } from '@angular/router';

@Component({
  selector: 'app-stand-menu-page',
  templateUrl: './stand-menu-page.component.html',
  styleUrls: ['./stand-menu-page.component.css']
})
/** Lists and manages all products for the authenticated stand. */
export class StandMenuPageComponent implements OnInit, OnDestroy {

  activeStandId: string | null = null;
  products: StandProductDto[] = [];
  filteredProducts: StandProductDto[] = [];
  modalVisible = false;
  selectedProductType: string | null = null;
  productTypes = ['FOOD', 'DRINK', 'ALCOHOL', 'OTHER'];

  private authSub?: Subscription;

  constructor(
    private readonly auth: AuthService,
    private readonly productService: StandProductService,
    private router: Router
  ) { }

  /** Loads the current stand context and retrieves the menu. */
  ngOnInit(): void {
    this.auth.loadCurrentUserIfTokenPresent();

    this.authSub = this.auth.currentUser$
      .pipe(filter((u): u is CurrentUser => u !== null && u.userType === 'Stand'))
      .subscribe((user) => {
        this.activeStandId = user.id;

        this.loadMenu();
      });
  }

  /** Cleans subscriptions when the component goes away. */
  ngOnDestroy(): void {
    this.authSub?.unsubscribe();
  }

  /** Fetches the menu from the backend and reapplies the active filter. */
  loadMenu(): void {
    if (!this.activeStandId) return;

    this.productService.getStandMenu(this.activeStandId).subscribe(data => {
      this.products = data;
      this.applyFilter();
      console.log('Produtos carregados: ', this.products);
    });
  }

  /** Filters the displayed products by the selected product type. */
  applyFilter(): void {
    if (!this.selectedProductType) {
      this.filteredProducts = this.products;
    } else {
      this.filteredProducts = this.products.filter(p => p.productType === this.selectedProductType);
    }
  }

  /** Changes the selected product type filter. */
  selectProductType(type: string | null): void {
    this.selectedProductType = type;
    this.applyFilter();
  }

  /** Toggles the active flag of a product and updates the view with the response. */
  onToggleProduct(product: StandProductDto): void {
    if (!this.activeStandId) return;

    this.productService.toggleProductStatus(this.activeStandId, product.id).subscribe(updatedProduct => {
      product.isActive = updatedProduct.isActive;
    });
  }

  /** Opens the modal to create a new product entry. */
  openAddProduct(): void {
    this.modalVisible = true;
  }

  /** Callback fired after a new product is successfully created. */
  onProductCreated(): void {
    this.modalVisible = false;
    this.selectedProductType = null;
    this.loadMenu();
  }

  /** Resets modal flag when the dialog closes without creation. */
  onModalClosed(): void {
    this.modalVisible = false;
  }

  /** Navigates to the standalone product details view. */
  openDetailsPage(productId: string): void {
    this.router.navigate(['stand-menu', productId]);
  }
}