
import { ElementRef, Directive,  Input, OnInit, Renderer2, NgZone } from '@angular/core';

import { MatLegacySnackBar as MatSnackBar } from '@angular/material/legacy-snack-bar';


import { PersistanceService } from '../services/persistance.service';

// import { FavoriteDto } from '..//models/favoriteDto';

@Directive({
  selector: '[favoriteLink]'
})
export class FavoriteLinkDirective implements OnInit {

  constructor(private el: ElementRef, private persistanceService: PersistanceService, private ngZone: NgZone, private renderer: Renderer2, private snackBar: MatSnackBar ) { }

  @Input("favoriteLink") favoriteLinkModel: FavoriteLinkModel | null = null;

  ngOnInit() {
    if (this.favoriteLinkModel)
      this.renderFevoriteLink(this.persistanceService.isFavorite(this.favoriteLinkModel.entityType, this.favoriteLinkModel.id));
  }

  showSnackbar(msg: string) { this.snackBar.open(msg, 'Dismiss', { verticalPosition: 'top', duration:(1000*4) }); }

  renderFevoriteLink(isFavorite: boolean) {
    // TODO: Shared Component!
    const h = "<span style='position:relative;left:8px;top:8px;cursor:pointer;'>"+ this.getFevoriteLink(isFavorite) +"</span>";
    this.renderer.setProperty(this.el.nativeElement, "innerHTML", h);

    this.el.nativeElement.querySelector('span').addEventListener("click", () => { 
      if (this.favoriteLinkModel) {
        const isFavorite = this.persistanceService.isFavorite(this.favoriteLinkModel.entityType, this.favoriteLinkModel.id);

        if (isFavorite) {
          this.persistanceService.removeFavorite(this.favoriteLinkModel.entityType, this.favoriteLinkModel.id);
        }
        else {
          if (!this.persistanceService.addFavorite(this.favoriteLinkModel.entityType, this.favoriteLinkModel.id, this.favoriteLinkModel.getTitle.toString())) {
            this.showSnackbar("You have reached the maximum allowed number of favorites."); return;
          }
        }

        this.renderer.setProperty(this.el.nativeElement.querySelector('span'), "innerHTML", this.getFevoriteLink(!isFavorite));
      }
    });
  }

  getFevoriteLink(isFavorite: boolean): string {
    return "<span class='material-icons' title='Click to "+ (isFavorite? "remove from Favorites": "add to Favorites") +"'>"+ (isFavorite? "star": "star_border")  +"</span>";
  }
}
class FavoriteLinkModel {
  constructor(public entityType: string, public id: number, public getTitle: Function) { /* NOP */ }
}
