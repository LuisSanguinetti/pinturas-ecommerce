import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { DiscountType, Promotion, PromotionTarget } from '../models/promotion.models';

export interface PromotionBody {
  name: string;
  discountType: DiscountType;
  value: number;
  startsAt: string;
  endsAt: string;
  stackable: boolean;
  targets: PromotionTarget[];
}

@Injectable({ providedIn: 'root' })
export class PromotionService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiBaseUrl}/promotions`;

  // Admin sees all promotions (active + scheduled + expired).
  listAll(): Observable<Promotion[]> {
    return this.http.get<Promotion[]>(this.baseUrl);
  }

  create(body: PromotionBody): Observable<Promotion> {
    return this.http.post<Promotion>(this.baseUrl, body);
  }

  update(id: string, body: PromotionBody): Observable<Promotion> {
    return this.http.put<Promotion>(`${this.baseUrl}/${id}`, body);
  }

  remove(id: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }
}
