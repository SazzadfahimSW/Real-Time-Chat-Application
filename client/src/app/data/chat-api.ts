import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { API_BASE } from '../core/config';
import { MessagePage, RegisterRequest, Tokens, UserResponse } from '../domain/models';

@Injectable({ providedIn: 'root' })
export class ChatApi {
  private readonly http = inject(HttpClient);

  register(body: RegisterRequest) {
    return this.http.post<UserResponse>(`${API_BASE}/api/User/Register`, body);
  }

  login(userName: string, password: string) {
    return this.http.post<Tokens>(`${API_BASE}/api/User/Login`, { userName, password });
  }

  users() {
    return this.http.get<UserResponse[]>(`${API_BASE}/api/User/Get`);
  }

  history(withUser: string, limit = 50, cursor: string | null = null) {
    let params = new HttpParams().set('limit', limit);

    if (cursor) params = params.set('cursor', cursor);

    return this.http.get<MessagePage>(
      `${API_BASE}/api/Messages/${encodeURIComponent(withUser)}`, { params });
  }

  since(cursor: string | null, limit = 100) {
    let params = new HttpParams().set('limit', limit);

    if (cursor) params = params.set('cursor', cursor);

    return this.http.get<MessagePage>(`${API_BASE}/api/Messages/since`, { params });
  }

  unread() {
    return this.http.get<Record<string, number>>(`${API_BASE}/api/Unread`);
  }

  clearUnread(withUser: string) {
    return this.http.delete<void>(`${API_BASE}/api/Unread/${encodeURIComponent(withUser)}`);
  }
}