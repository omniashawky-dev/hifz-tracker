import { Component, OnInit, inject, signal } from '@angular/core';
import { ApiService, AlertsResponse } from '../core/api.service';

@Component({
  selector: 'app-alerts',
  standalone: true,
  template: `
    <section class="page">
      <header class="page-head">
        <div>
          <h1>Alerts</h1>
          <p class="muted">What needs reordering, and what expires within 60 days.</p>
        </div>
      </header>

      <div class="columns">
        <div class="card">
          <h2>Low stock</h2>
          @if (alerts()?.lowStock?.length) {
            <ul>
              @for (item of alerts()!.lowStock; track item.id) {
                <li>
                  <strong>{{ item.name }}</strong>
                  <span class="muted"> — {{ item.stockOnHand }} left, reorder at {{ item.reorderLevel }}</span>
                </li>
              }
            </ul>
          } @else {
            <p class="muted">Everything is above its reorder level.</p>
          }
        </div>

        <div class="card">
          <h2>Expiring soon</h2>
          @if (alerts()?.expiringSoon?.length) {
            <ul>
              @for (batch of alerts()!.expiringSoon; track batch.id) {
                <li>
                  <strong>{{ batch.productName }}</strong>
                  <span class="muted">
                    — batch {{ batch.batchNumber }}, {{ batch.quantityOnHand }} units,
                    expires {{ batch.expiryDate }} ({{ batch.daysLeft }} days)
                  </span>
                </li>
              }
            </ul>
          } @else {
            <p class="muted">No batches expiring in the next 60 days.</p>
          }
        </div>
      </div>
    </section>
  `,
})
export class AlertsComponent implements OnInit {
  private readonly api = inject(ApiService);
  readonly alerts = signal<AlertsResponse | null>(null);

  ngOnInit(): void {
    this.api.getAlerts().subscribe((alerts) => this.alerts.set(alerts));
  }
}
