import { Component, OnInit } from '@angular/core';
import { CacheManagementService } from '../cache-management-service.service';

@Component({
  selector: 'app-cache-management',
  templateUrl: './cache-management.component.html',
  styleUrls: ['./cache-management.component.css']
})
export class CacheManagementComponent implements OnInit {

  constructor(private cacheManagementSerivce: CacheManagementService) { }

  ngOnInit(): void {
    this.cacheManagementSerivce.getCarrierCache().subscribe({
      next: (response) => {
        console.log(response);
      },
      error: (error) => {
        console.log(`Error: ${error}`);
      }
    });
  }

}
