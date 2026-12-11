import { Component, OnInit, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { ApiService, DueRevision, Grade } from '../core/api.service';
import { AuthService } from '../core/auth.service';

@Component({
  selector: 'app-revisions',
  standalone: true,
  imports: [DatePipe],
  template: `
    <section class="page">
      <header class="page-head">
        <div>
          <h1>Revision queue</h1>
          <p class="muted">Portions due today or earlier. Every completion schedules the next step.</p>
        </div>
      </header>

      @if (message()) {
        <p class="notice">{{ message() }}</p>
      }

      <table>
        <thead>
          <tr>
            <th>Student</th>
            <th>Surah</th>
            <th>Ayat</th>
            <th>Due</th>
            <th class="num">Step</th>
            <th>Complete</th>
          </tr>
        </thead>
        <tbody>
          @for (item of due(); track item.id) {
            <tr>
              <td><strong>{{ item.studentName }}</strong></td>
              <td>{{ item.surahName }}</td>
              <td>{{ item.fromAyah }}–{{ item.toAyah }}</td>
              <td>{{ item.dueOn | date: 'dd MMM yyyy' }}</td>
              <td class="num">{{ item.stage + 1 }}</td>
              <td>
                @if (isTeacher()) {
                  <div class="actions">
                    <button type="button" (click)="complete(item, 'Excellent')">Excellent</button>
                    <button type="button" class="ghost" (click)="complete(item, 'Good')">Good</button>
                    <button type="button" class="ghost" (click)="complete(item, 'Repeat')">Repeat</button>
                  </div>
                } @else {
                  <span class="muted">—</span>
                }
              </td>
            </tr>
          } @empty {
            <tr><td colspan="6" class="muted">Nothing due. Good sign.</td></tr>
          }
        </tbody>
      </table>
    </section>
  `,
})
export class RevisionsComponent implements OnInit {
  private readonly api = inject(ApiService);
  private readonly auth = inject(AuthService);

  readonly due = signal<DueRevision[]>([]);
  readonly message = signal('');
  readonly isTeacher = signal(this.auth.user()?.role === 'Teacher');

  ngOnInit(): void {
    this.load();
  }

  complete(item: DueRevision, grade: Grade): void {
    this.api.completeRevision(item.id, grade).subscribe({
      next: () => {
        this.message.set(`${item.surahName} (${item.studentName}) marked ${grade.toLowerCase()} and rescheduled.`);
        this.load();
      },
      error: (err) => this.message.set(err?.error?.message ?? 'Could not save the revision.'),
    });
  }

  private load(): void {
    this.api.getDue().subscribe((due) => this.due.set(due));
  }
}
