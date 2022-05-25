import { EventEmitter, Injectable, Output } from '@angular/core';

import { FavoriteDto } from '../models/favoriteDto';


@Injectable()
export class PersistanceService {
  constructor() {}

  @Output() favoritesChange = new EventEmitter();

  readonly persistanceKeyPrefix  = "CMS_";
  readonly maxFavoritesPerEntity = 6;

  getColumnPersistanceKey(entityType: string, columnName: string): string { return this.persistanceKeyPrefix + entityType +"_Column"+ columnName; }

  columnVisible(entityType: string, columnName: string, visibleByDefault: boolean = true): boolean {
    const v = this.get(this.getColumnPersistanceKey(entityType, columnName)); return v === null && visibleByDefault? true: v;
  }

  /*
   * Favorites.
   */
  getFavorites(entityType: string): FavoriteDto [] {
    const favorites = this.get(this.persistanceKeyPrefix + entityType +"_Favorites");

    return !favorites? []: favorites;
  }

  setFavorites(entityType: string, favorites: FavoriteDto[]): void {
    this.set(this.persistanceKeyPrefix + entityType +"_Favorites", favorites);
  }

  getFavorite(entityType: string, id:number): FavoriteDto | undefined {
    const favorites = this.getFavorites(entityType);

    return favorites.length? favorites.find(f => f.id.toString() === id.toString()): undefined;
  }

  isFavorite(entityType: string, id:number): boolean {
    const favorite = this.getFavorite(entityType, id);
      
    return (favorite && favorite.id.toString() === id.toString())? true : false;
  }

  addFavorite(entityType: string, id: number, title: string): boolean {
    if (!this.isFavorite(entityType, id)) {
      const favorites = this.getFavorites(entityType);

      if (favorites.length >= this.maxFavoritesPerEntity) return false;

      favorites.push(new FavoriteDto(entityType, id, title));

      this.setFavorites(entityType, favorites);

      this.favoritesChange.emit(favorites); return true;      
    }

    return true;
  }

  removeFavorite(entityType: string, id: number): boolean {
    if (this.isFavorite(entityType, id)) {
      const favorites = this.getFavorites(entityType);

      favorites.splice(favorites.findIndex(f => f.id.toString() === id.toString()), 1);

      this.setFavorites(entityType, favorites);

      this.favoritesChange.emit(favorites); return true;   
    }

    return false;
  }

  /*
   * Low level Brrowser local storage setter/getter.
   */

  set(key: string, data: any): void {
    try {
      localStorage.setItem(key, JSON.stringify(data));
    } catch (e) {
      console.error('Error saving to localStorage', e);
    }
  }

  get(key: string) {
    try {
      const v = localStorage.getItem(key); return v? JSON.parse(v): v;
    } catch (e) {
      console.error('Error getting data from localStorage', e);
      return null;
    }
  }
}
