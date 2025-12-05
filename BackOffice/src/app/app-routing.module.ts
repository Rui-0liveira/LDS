import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { StandOrdersPageComponent } from './components/stand-orders-page/stand-orders-page.component';
import { LoginComponent } from './components/login/login.component';
import { AdminPageComponent } from './components/admin-page/admin-page.component';
import { EventPageComponent } from './components/event-page/event-page.component';
import { AuthGuard, RoleGuard } from './guards/auth.guard';
import { StandMenuPageComponent } from './components/stand-menu-page/stand-menu-page.component';
import { StandProfileEditComponent } from './components/stand-profile-edit/stand-profile-edit.component';
import { ProductDetailsPageComponent } from './components/product-details-page/product-details-page.component';
import { StandPostsPageComponent } from './components/stand-posts-page/stand-posts-page.component';

const routes: Routes = [
    {
        path: 'login',
        component: LoginComponent
    },

    {
        path: '',
        redirectTo: 'login',
        pathMatch: 'full'
    },

    {
        path: 'stand-orders',
        component: StandOrdersPageComponent,
        canActivate: [RoleGuard],
        data: { roles: ['Stand'] }
    },
    {
        path: 'admin',
        component: AdminPageComponent,
        canActivate: [RoleGuard],
        data: { roles: ['Admin'] }
    },
    {
        path: 'event',
        component: EventPageComponent,
        canActivate: [RoleGuard],
        data: { roles: ['Event'] }
    },

    {
        path: 'stand-menu',
        component: StandMenuPageComponent,
        canActivate: [RoleGuard],
        data: { roles: ['Stand'] }
    },

    {
        path: 'stand-profile',
        component: StandProfileEditComponent,
        canActivate: [RoleGuard],
        data: { roles: ['Stand'] }

    },

    {
        path: 'stand-posts',
        component: StandPostsPageComponent,
        canActivate: [RoleGuard],
        data: { roles: ['Stand'] }
    },

    {
        path: 'stand-menu/:id',
        component: ProductDetailsPageComponent,
        canActivate: [RoleGuard],
        data: { roles: ['Stand'] }
    },

    {
        path: '**',
        redirectTo: 'login'
    }

];

@NgModule({
    imports: [RouterModule.forRoot(routes)],
    exports: [RouterModule]
})
/** Declares the navigation map and exports RouterModule to the rest of the app. */
export class AppRoutingModule { }
