import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { StandOrdersPageComponent } from './components/stand-orders-page/stand-orders-page.component';

const routes: Routes = [
    {
        path: '',
        redirectTo: 'stand-orders',
        pathMatch: 'full'
    },
    {
        path: 'stand-orders',
        component: StandOrdersPageComponent
    },
    {
        path: '**',
        redirectTo: 'stand-orders'
    }
];

@NgModule({
    imports: [RouterModule.forRoot(routes)],
    exports: [RouterModule]
})
export class AppRoutingModule { }
