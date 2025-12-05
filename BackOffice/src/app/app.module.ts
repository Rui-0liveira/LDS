import { NgModule } from '@angular/core';
import { BrowserModule } from '@angular/platform-browser';
import { FormsModule } from '@angular/forms';
import { HttpClientModule, HTTP_INTERCEPTORS } from '@angular/common/http';

import { AppComponent } from './app.component';
import { LoginComponent } from './components/login/login.component';
import { AdminPageComponent } from './components/admin-page/admin-page.component';
import { EventPageComponent } from './components/event-page/event-page.component';
import { AuthInterceptor } from './auth/auth.interceptor';
import { StandOrdersComponent } from './components/stand-orders/stand-orders.component';
import { StandOrdersPageComponent } from './components/stand-orders-page/stand-orders-page.component';
import { StandMenuPageComponent } from './components/stand-menu-page/stand-menu-page.component';
import { StandAddProductModalComponent } from './components/stand-add-product-modal/stand-add-product-modal.component';
import { ProductDetailsPageComponent } from './components/product-details-page/product-details-page.component';
import { StandProfileEditComponent } from './components/stand-profile-edit/stand-profile-edit.component';
import { SidebarComponent } from './components/sidebar/sidebar.component';
import { PickupCodeModalComponent } from './components/pickup-code-modal/pickup-code-modal.component';
import { StandPostsPageComponent } from './components/stand-posts-page/stand-posts-page.component';

import { AppRoutingModule } from './app-routing.module';

@NgModule({
  declarations: [AppComponent,
    StandOrdersComponent,
    StandOrdersPageComponent,
    LoginComponent,
    AdminPageComponent,
    EventPageComponent,
    StandMenuPageComponent,
    StandAddProductModalComponent,
    StandProfileEditComponent,
    ProductDetailsPageComponent,
    SidebarComponent,
    PickupCodeModalComponent,
    StandPostsPageComponent
  ],
  imports: [BrowserModule, FormsModule, HttpClientModule, AppRoutingModule],
  providers: [
    {
      provide: HTTP_INTERCEPTORS,
      useClass: AuthInterceptor,
      multi: true
    }
  ],
  bootstrap: [AppComponent]
})
/** Root Angular module that wires components, routing and HTTP interceptors. */
export class AppModule { }
