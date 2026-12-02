import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { Student } from './student.model';
import { StudentCreateRequest } from './student-create-request.model';
import { API_BASE_URL } from '../core/api/api-url';

@Injectable({ providedIn: 'root' })
export class StudentService {
  private readonly http = inject(HttpClient);
  private readonly studentsUrl = `${API_BASE_URL}/students`;

  getStudents(): Observable<Student[]> {
    return this.http.get<Student[]>(this.studentsUrl);
  }

  getStudentById(id: number): Observable<Student> {
    return this.http.get<Student>(`${this.studentsUrl}/${id}`);
  }

  createStudent(request: StudentCreateRequest): Observable<Student> {
    return this.http.post<Student>(this.studentsUrl, request);
  }
}
