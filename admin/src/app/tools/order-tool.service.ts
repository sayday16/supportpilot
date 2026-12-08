import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { OrderLookup, OrderStatusTool, SaveOrderStatusTool } from '../core/api.models';

const url = '/api/tools/order-status';

@Injectable({ providedIn: 'root' })
export class OrderToolService {
  private readonly http = inject(HttpClient);

  get(): Observable<OrderStatusTool> {
    return this.http.get<OrderStatusTool>(url);
  }

  save(request: SaveOrderStatusTool): Observable<OrderStatusTool> {
    return this.http.put<OrderStatusTool>(url, request);
  }

  remove(): Observable<void> {
    return this.http.delete<void>(url);
  }

  test(orderNumber: string): Observable<OrderLookup> {
    return this.http.post<OrderLookup>(`${url}/test`, { orderNumber });
  }
}
