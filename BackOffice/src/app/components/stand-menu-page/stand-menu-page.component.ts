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
export class StandMenuPageComponent implements OnInit, OnDestroy{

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

  ngOnInit(): void {
    this.auth.loadCurrentUserIfTokenPresent();
    
    this.authSub = this.auth.currentUser$
      .pipe(filter((u): u is CurrentUser => u !== null && u.userType === 'Stand'))
      .subscribe((user) => {
        this.activeStandId = user.id;
        
        this.loadMenu();
      });
  }

  ngOnDestroy(): void {
    this.authSub?.unsubscribe();
  }

  loadMenu(): void {
    if(!this.activeStandId) return;

    this.productService.getStandMenu(this.activeStandId).subscribe(data => {
        this.products = data;
        this.applyFilter();
        console.log('Produtos carregados: ', this.products);
    });
  }

  applyFilter(): void {
    if (!this.selectedProductType) {
      this.filteredProducts = this.products;
    } else {
      this.filteredProducts = this.products.filter(p => p.productType === this.selectedProductType);
    }
  }

  selectProductType(type: string | null): void {
    this.selectedProductType = type;
    this.applyFilter();
  }

  onToggleProduct(product: StandProductDto): void{
    if(!this.activeStandId) return;

    this.productService.toggleProductStatus(this.activeStandId, product.id).subscribe(updatedProduct => {
        product.isActive = updatedProduct.isActive;
    });
  }

  openAddProduct(): void{
    this.modalVisible = true;
  }

  onProductCreated(): void{
    this.modalVisible = false;
    this.selectedProductType = null;
    this.loadMenu();
  }

  onModalClosed(): void{
    this.modalVisible = false;
  }

  openDetailsPage(productId: string): void {
    this.router.navigate(['stand-menu', productId]);
  }
}