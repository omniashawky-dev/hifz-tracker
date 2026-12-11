import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { API_BASE_URL } from './config';

export type Grade = 'Excellent' | 'Good' | 'Repeat';

export interface StudentProgress {
  studentId: number;
  fullName: string;
  level: string;
  sessionCount: number;
  totalAyatMemorised: number;
  openRevisions: number;
  lastSessionDate: string | null;
  lastSurah: string | null;
}

export interface DueRevision {
  id: number;
  studentId: number;
  studentName: string;
  surahName: string;
  fromAyah: number;
  toAyah: number;
  dueOn: string;
  stage: number;
  lastGrade: string | null;
}

@Injectable({ providedIn: 'root' })
export class ApiService {
  constructor(private readonly http: HttpClient) {}

  getStudents() {
    return this.http.get<StudentProgress[]>(`${API_BASE_URL}/students`);
  }

  createStudent(fullName: string, guardianName: string, level: string) {
    return this.http.post(`${API_BASE_URL}/students`, { fullName, guardianName, level });
  }

  recordSession(
    studentId: number,
    sessionDate: string,
    surahName: string,
    fromAyah: number,
    toAyah: number,
    grade: Grade,
    notes: string
  ) {
    return this.http.post(`${API_BASE_URL}/sessions`, {
      studentId,
      sessionDate,
      surahName,
      fromAyah,
      toAyah,
      grade,
      notes,
    });
  }

  getDue(date?: string) {
    let params = new HttpParams();
    if (date) {
      params = params.set('date', date);
    }
    return this.http.get<DueRevision[]>(`${API_BASE_URL}/revisions/due`, { params });
  }

  completeRevision(id: number, grade: Grade) {
    return this.http.post(`${API_BASE_URL}/revisions/${id}/complete`, { grade });
  }
}
