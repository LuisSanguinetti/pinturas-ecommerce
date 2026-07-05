import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { Section } from '../models/catalog.models';

@Injectable({ providedIn: 'root' })
export class SectionService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiBaseUrl}/sections`;

  list(): Observable<Section[]> {
    return this.http.get<Section[]>(this.baseUrl);
  }

  create(body: { name: string; slug: string }): Observable<Section> {
    return this.http.post<Section>(this.baseUrl, body);
  }

  update(id: string, body: { name: string; slug: string }): Observable<Section> {
    return this.http.put<Section>(`${this.baseUrl}/${id}`, body);
  }

  remove(id: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }
}
