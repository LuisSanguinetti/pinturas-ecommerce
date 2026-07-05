import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { Order, OrderItem, OrderStatus } from '../models/order.models';
import { Paged } from '../models/catalog.models';

@Injectable({ providedIn: 'root' })
export class OrderService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiBaseUrl}/orders`;

  // Admin: paginated list of all orders (newest first).
  list(page = 1, pageSize = 20): Observable<Paged<Order>> {
    const params = new HttpParams().set('page', String(page)).set('pageSize', String(pageSize));
    return this.http.get<Paged<Order>>(this.baseUrl, { params });
  }

  get(orderId: string): Observable<Order> {
    return this.http.get<Order>(`${this.baseUrl}/${orderId}`);
  }

  items(orderId: string): Observable<OrderItem[]> {
    return this.http.get<OrderItem[]>(`${this.baseUrl}/${orderId}/items`);
  }

  updateStatus(orderId: string, status: OrderStatus): Observable<Order> {
    return this.http.put<Order>(`${this.baseUrl}/${orderId}/status`, { status });
  }

  confirmPayment(orderId: string, approved: boolean): Observable<Order> {
    return this.http.post<Order>(`${this.baseUrl}/${orderId}/confirm-payment`, { approved });
  }
}
