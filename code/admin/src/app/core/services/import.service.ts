import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ImportResult } from '../models/promotion.models';

@Injectable({ providedIn: 'root' })
export class ImportService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiBaseUrl}/import/products`;

  importProducts(file: File, format: string, dryRun: boolean): Observable<ImportResult> {
    const form = new FormData();
    form.append('file', file);
    const params = new HttpParams().set('format', format).set('dryRun', String(dryRun));
    return this.http.post<ImportResult>(this.baseUrl, form, { params });
  }
}
