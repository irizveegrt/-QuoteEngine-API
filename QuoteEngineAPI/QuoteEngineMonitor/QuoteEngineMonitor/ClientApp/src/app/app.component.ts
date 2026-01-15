import { Component } from '@angular/core';

@Component({
    selector: 'app-root',
    templateUrl: './app.component.html',
    styleUrls: ['./app.component.css',
        '../assets/styles/granite-material-theme.scss',
        './app-material.component.css',
        './app-granite.component.css',
        '../assets/styles/matColorPalette.css'
    ],
    standalone: false
})
  
export class AppComponent {
  title = 'CostManagementSystem';
}
