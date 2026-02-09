import { Component, OnInit, ViewChild } from '@angular/core';
import { DiaMappingService } from '../dia-mapping.service';
import { IDIAGraniteNetMapping } from '../dia-mapping-model';
import { MatTableDataSource } from '@angular/material/table';
import { MatSort } from '@angular/material/sort';
import { MatPaginator } from '@angular/material/paginator';

@Component({
  selector: 'dia-mapping',
  templateUrl: './dia-mapping.component.html',
  styleUrl: './dia-mapping.component.css',
  standalone: false
})
export class DiaMappingComponent implements OnInit {
  constructor(
    private diaMappingService: DiaMappingService
  ) { }

  isLoading = false;
  @ViewChild(MatSort) sort!: MatSort;
  @ViewChild(MatPaginator) paginator!: MatPaginator;

  granteNetworkDataSource: IDIAGraniteNetMapping[] = [];
  granteNetworkTableSource!: MatTableDataSource<IDIAGraniteNetMapping>;
  displayedColumns: string[] = ['providerName', 'networkStatus'];

  ngOnInit() {
    this.isLoading = true;
    this.diaMappingService.getDIAGraniteNetworkMappingList().subscribe(
      data => {
        this.granteNetworkDataSource = data;
        this.granteNetworkTableSource = new MatTableDataSource<IDIAGraniteNetMapping>(this.granteNetworkDataSource);
        this.granteNetworkTableSource.sort = this.sort;
        this.granteNetworkTableSource.paginator = this.paginator;
        this.isLoading = false;
      },
      error => {
        console.log(error);
        this.isLoading = false;
      }
    );
  }
}
