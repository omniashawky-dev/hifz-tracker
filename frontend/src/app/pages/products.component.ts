import { Component, OnInit, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { DecimalPipe } from '@angular/common';
import { ApiService, Product } from '../core/api.service';

@Component({
  selector: 'app-products',
  standalone: true,
  imports: [ReactiveFormsModule, DecimalPipe],
  template: `
    <section class="page">
      <header class="page-head">
        <div>
          <h1>Stock</h1>
          <p class="muted">Products, stock on hand and the nearest expiry date.</p>
        </div>

        <input
          class="search"
          placeholder="Search by name or generic…"
          [value]="search()"
          (input)="onSearch($event)"
        />
      </header>

      @if (message()) {
        <p class="notice">{{ message() }}</p>
      }

      <table>
        <thead>
          <tr>
            <th>Product</th>
            <th>Form</th>
            <th class="num">Price</th>
            <th class="num">On hand</th>
            <th>Nearest expiry</th>
            <th>Dispense</th>
          </tr>
        </thead>
        <tbody>
          @for (product of products(); track product.id) {
            <tr [class.low]="product.stockOnHand <= product.reorderLevel">
              <td>
                <strong>{{ product.name }}</strong>
                @if (product.genericName) {
                  <span class="muted"> · {{ product.genericName }}</span>
                }
              </td>
              <td>{{ product.form }}</td>
              <td class="num">{{ product.unitPrice | number: '1.2-2' }}</td>
              <td class="num">
                {{ product.stockOnHand }}
                @if (product.stockOnHand <= product.reorderLevel) {
                  <span class="tag">low</span>
                }
              </td>
              <td>{{ product.nearestExpiry ?? '—' }}</td>
              <td>
                <form class="dispense" [formGroup]="dispenseForm" (ngSubmit)="dispense(product)">
                  <input type="number" min="1" formControlName="quantity" aria-label="Quantity" />
                  <input formControlName="reference" placeholder="RX ref" aria-label="Reference" />
                  <button type="submit" [disabled]="dispenseForm.invalid">Dispense</button>
                </form>
              </td>
            </tr>
          } @empty {
            <tr>
              <td colspan="6" class="muted">No products match that search.</td>
            </tr>
          }
        </tbody>
      </table>
    </section>
  `,
})
export class ProductsComponent implements OnInit {
  private readonly api = inject(ApiService);
  private readonly fb = inject(FormBuilder);

  readonly products = signal<Product[]>([]);
  readonly search = signal('');
  readonly message = signal('');

  readonly dispenseForm = this.fb.nonNullable.group({
    quantity: [1, [Validators.required, Validators.min(1)]],
    reference: [''],
  });

  ngOnInit(): void {
    this.load();
  }

  onSearch(event: Event): void {
    const value = (event.target as HTMLInputElement).value;
    this.search.set(value);
    this.load(value);
  }

  dispense(product: Product): void {
    if (this.dispenseForm.invalid) {
      return;
    }

    const { quantity, reference } = this.dispenseForm.getRawValue();

    this.api.dispense(product.id, quantity, reference).subscribe({
      next: (result) => {
        const batches = result.lines.map((l) => `${l.batchNumber} × ${l.quantity}`).join(', ');
        this.message.set(`Dispensed ${result.quantity} of ${product.name} from ${batches}.`);
        this.dispenseForm.reset({ quantity: 1, reference: '' });
        this.load(this.search());
      },
      error: (err) => {
        this.message.set(err?.error?.message ?? 'Could not dispense this product.');
      },
    });
  }

  private load(search = ''): void {
    this.api.getProducts(search).subscribe((products) => this.products.set(products));
  }
}
