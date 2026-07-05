import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { Category } from '../models/catalog.models';

export interface CategoryBody {
  name: string;
  slug: string;
  parentCategoryId: string | null;
  sectionId: string | null;
}

@Injectable({ providedIn: 'root' })
export class CategoryService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiBaseUrl}/categories`;

  list(sectionId?: string): Observable<Category[]> {
    let params = new HttpParams();
    if (sectionId) {
      params = params.set('sectionId', sectionId);
    }
    return this.http.get<Category[]>(this.baseUrl, { params });
  }

  create(body: CategoryBody): Observable<Category> {
    return this.http.post<Category>(this.baseUrl, body);
  }

  update(id: string, body: CategoryBody): Observable<Category> {
    return this.http.put<Category>(`${this.baseUrl}/${id}`, body);
  }

  remove(id: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }
}
