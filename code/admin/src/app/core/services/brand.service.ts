import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { Brand } from '../models/catalog.models';

@Injectable({ providedIn: 'root' })
export class BrandService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiBaseUrl}/brands`;

  list(): Observable<Brand[]> {
    return this.http.get<Brand[]>(this.baseUrl);
  }

  create(body: { name: string }): Observable<Brand> {
    return this.http.post<Brand>(this.baseUrl, body);
  }

  update(id: string, body: { name: string }): Observable<Brand> {
    return this.http.put<Brand>(`${this.baseUrl}/${id}`, body);
  }

  remove(id: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }
}
