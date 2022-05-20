import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { AppRoutingGuard } from './shared/services/app-routing-guard.service';

const routes: Routes = [  
    { 
      path: '', 
      children: [
        {
          path: '', 
          redirectTo: '/healthcheck', 
          pathMatch: 'full',
 //          canActivate: [AppRoutingGuard]
        }
      ]
    }
];

@NgModule({
  imports: [RouterModule.forRoot(routes, {onSameUrlNavigation: 'reload'})],
  exports: [RouterModule]
})
export class AppRoutingModule { }
