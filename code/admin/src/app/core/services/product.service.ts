import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { Inventory, Paged, Product, Variant } from '../models/catalog.models';

export interface ProductBody {
  code: string;
  name: string;
  description: string | null;
  sectionId: string | null;
  categoryId: string | null;
  brandId: string | null;
  basePrice: number;
  ivaRate: number;
  imesiRate: number;
  imageUrl: string | null;
}

export interface VariantBody {
  sku: string;
  color: string;
  sizeLiters: number;
  priceOverride: number | null;
  initialStock?: number;
}

@Injectable({ providedIn: 'root' })
export class ProductService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiBaseUrl}/products`;

  list(opts: { sectionId?: string; categoryId?: string; brandId?: string; page?: number; pageSize?: number } = {}): Observable<Paged<Product>> {
    let params = new HttpParams();
    for (const [key, value] of Object.entries(opts)) {
      if (value !== undefined && value !== null && value !== '') {
        params = params.set(key, String(value));
      }
    }
    return this.http.get<Paged<Product>>(this.baseUrl, { params });
  }

  get(id: string): Observable<Product> {
    return this.http.get<Product>(`${this.baseUrl}/${id}`);
  }

  create(body: ProductBody): Observable<Product> {
    return this.http.post<Product>(this.baseUrl, body);
  }

  update(id: string, body: ProductBody): Observable<Product> {
    return this.http.put<Product>(`${this.baseUrl}/${id}`, body);
  }

  remove(id: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }

  listVariants(productId: string): Observable<Variant[]> {
    return this.http.get<Variant[]>(`${this.baseUrl}/${productId}/variants`);
  }

  addVariant(productId: string, body: VariantBody): Observable<Variant> {
    return this.http.post<Variant>(`${this.baseUrl}/${productId}/variants`, body);
  }

  updateVariant(variantId: string, body: VariantBody): Observable<Variant> {
    return this.http.put<Variant>(`${this.baseUrl}/variants/${variantId}`, body);
  }

  removeVariant(variantId: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/variants/${variantId}`);
  }

  setStock(variantId: string, quantityOnHand: number): Observable<Inventory> {
    return this.http.put<Inventory>(`${this.baseUrl}/variants/${variantId}/stock`, { quantityOnHand });
  }
}
