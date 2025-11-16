import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { StandOrdersPageComponent } from './components/stand-orders-page/stand-orders-page.component';
import { LoginComponent } from './components/login/login.component';
import { AuthGuard, RoleGuard } from './guards/auth.guard';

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
        //canActivate: [RoleGuard],
        //data: { roles: ['Stand'] }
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
export class AppRoutingModule { }
