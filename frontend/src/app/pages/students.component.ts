import { Component, OnInit, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ApiService, Grade, StudentProgress } from '../core/api.service';
import { AuthService } from '../core/auth.service';

@Component({
  selector: 'app-students',
  standalone: true,
  imports: [ReactiveFormsModule, DatePipe],
  template: `
    <section class="page">
      <header class="page-head">
        <div>
          <h1>Students</h1>
          <p class="muted">Memorisation progress and open revisions per student.</p>
        </div>
      </header>

      @if (message()) {
        <p class="notice">{{ message() }}</p>
      }

      <table>
        <thead>
          <tr>
            <th>Student</th>
            <th>Level</th>
            <th class="num">Sessions</th>
            <th class="num">Ayat memorised</th>
            <th class="num">Open revisions</th>
            <th>Last session</th>
          </tr>
        </thead>
        <tbody>
          @for (student of students(); track student.studentId) {
            <tr>
              <td><strong>{{ student.fullName }}</strong></td>
              <td>{{ student.level }}</td>
              <td class="num">{{ student.sessionCount }}</td>
              <td class="num">{{ student.totalAyatMemorised }}</td>
              <td class="num">{{ student.openRevisions }}</td>
              <td class="muted">
                @if (student.lastSessionDate) {
                  {{ student.lastSessionDate | date: 'dd MMM yyyy' }} · {{ student.lastSurah }}
                } @else {
                  —
                }
              </td>
            </tr>
          } @empty {
            <tr><td colspan="6" class="muted">No students yet.</td></tr>
          }
        </tbody>
      </table>

      @if (isTeacher()) {
        <div class="columns">
          <div class="card">
            <h2>Add a student</h2>
            <form class="stack" [formGroup]="studentForm" (ngSubmit)="addStudent()">
              <label>Full name <input formControlName="fullName" /></label>
              <label>Guardian <input formControlName="guardianName" placeholder="Optional" /></label>
              <label>
                Level
                <select formControlName="level">
                  <option>Beginner</option>
                  <option>Intermediate</option>
                  <option>Advanced</option>
                </select>
              </label>
              <button type="submit" [disabled]="studentForm.invalid">Add student</button>
            </form>
          </div>

          <div class="card">
            <h2>Record a session</h2>
            <form class="stack" [formGroup]="sessionForm" (ngSubmit)="recordSession()">
              <label>
                Student
                <select formControlName="studentId">
                  @for (student of students(); track student.studentId) {
                    <option [value]="student.studentId">{{ student.fullName }}</option>
                  }
                </select>
              </label>
              <label>Date <input type="date" formControlName="sessionDate" /></label>
              <label>Surah <input formControlName="surahName" placeholder="Al-Fatihah" /></label>
              <div class="row">
                <label>From ayah <input type="number" min="1" formControlName="fromAyah" /></label>
                <label>To ayah <input type="number" min="1" formControlName="toAyah" /></label>
              </div>
              <label>
                Grade
                <select formControlName="grade">
                  <option>Excellent</option>
                  <option>Good</option>
                  <option>Repeat</option>
                </select>
              </label>
              <label>Notes <input formControlName="notes" placeholder="Optional" /></label>
              <button type="submit" [disabled]="sessionForm.invalid">Save session</button>
            </form>
          </div>
        </div>
      }
    </section>
  `,
})
export class StudentsComponent implements OnInit {
  private readonly api = inject(ApiService);
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(AuthService);

  readonly students = signal<StudentProgress[]>([]);
  readonly message = signal('');
  readonly isTeacher = signal(this.auth.user()?.role === 'Teacher');

  readonly studentForm = this.fb.nonNullable.group({
    fullName: ['', Validators.required],
    guardianName: [''],
    level: ['Beginner'],
  });

  readonly sessionForm = this.fb.nonNullable.group({
    studentId: [0, Validators.required],
    sessionDate: [new Date().toISOString().slice(0, 10), Validators.required],
    surahName: ['', Validators.required],
    fromAyah: [1, [Validators.required, Validators.min(1)]],
    toAyah: [1, [Validators.required, Validators.min(1)]],
    grade: ['Good' as Grade, Validators.required],
    notes: [''],
  });

  ngOnInit(): void {
    this.load();
  }

  addStudent(): void {
    if (this.studentForm.invalid) {
      return;
    }

    const { fullName, guardianName, level } = this.studentForm.getRawValue();
    this.api.createStudent(fullName, guardianName, level).subscribe({
      next: () => {
        this.message.set(`${fullName} was added.`);
        this.studentForm.reset({ fullName: '', guardianName: '', level: 'Beginner' });
        this.load();
      },
      error: (err) => this.message.set(err?.error?.message ?? 'Could not add the student.'),
    });
  }

  recordSession(): void {
    if (this.sessionForm.invalid) {
      return;
    }

    const value = this.sessionForm.getRawValue();
    this.api
      .recordSession(
        Number(value.studentId),
        value.sessionDate,
        value.surahName,
        value.fromAyah,
        value.toAyah,
        value.grade,
        value.notes
      )
      .subscribe({
        next: () => {
          this.message.set('Session saved and the next revision was scheduled.');
          this.sessionForm.patchValue({ surahName: '', fromAyah: 1, toAyah: 1, notes: '' });
          this.load();
        },
        error: (err) => this.message.set(err?.error?.message ?? 'Could not save the session.'),
      });
  }

  private load(): void {
    this.api.getStudents().subscribe((students) => {
      this.students.set(students);
      if (students.length && !this.sessionForm.controls.studentId.value) {
        this.sessionForm.patchValue({ studentId: students[0].studentId });
      }
    });
  }
}
