import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { API_BASE } from '../core/config';
import {
  Conversation, Invite, InvitePreview, MessagePage, RegisterRequest, Tokens, UploadTicket, UserResponse
} from '../domain/models';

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

  conversations() {
    return this.http.get<Conversation[]>(`${API_BASE}/api/Conversations`);
  }

  openDirect(withUser: string) {
    return this.http.post<Conversation>(
      `${API_BASE}/api/Conversations/direct/${encodeURIComponent(withUser)}`, {});
  }

  createGroup(name: string, members: string[]) {
    return this.http.post<Conversation>(
      `${API_BASE}/api/Conversations/group`, { name, members });
  }

  addMember(conversationId: string, userName: string) {
    return this.http.post<void>(
      `${API_BASE}/api/Conversations/${conversationId}/members/${encodeURIComponent(userName)}`, {});
  }

  removeMember(conversationId: string, userName: string) {
    return this.http.delete<void>(
      `${API_BASE}/api/Conversations/${conversationId}/members/${encodeURIComponent(userName)}`);
  }

  history(conversationId: string, limit = 50, cursor: string | null = null) {
    let params = new HttpParams().set('limit', limit);

    if (cursor) params = params.set('cursor', cursor);

    return this.http.get<MessagePage>(`${API_BASE}/api/Messages/${conversationId}`, { params });
  }

  since(cursor: string | null, limit = 100) {
    let params = new HttpParams().set('limit', limit);

    if (cursor) params = params.set('cursor', cursor);

    return this.http.get<MessagePage>(`${API_BASE}/api/Messages/since`, { params });
  }

  clearUnread(conversationId: string) {
    return this.http.delete<void>(`${API_BASE}/api/Unread/${conversationId}`);
  }

  uploadTicket(conversationId: string, file: File) {
    return this.http.post<UploadTicket>(`${API_BASE}/api/Attachments/ticket`, {
      conversationId,
      fileName: file.name,
      contentType: file.type,
      size: file.size
    });
  }

  upload(ticket: UploadTicket, file: File) {
    return this.http.put(ticket.uploadUrl, file, {
      headers: { 'Content-Type': ticket.contentType },
      responseType: 'text'
    });
  }

  attachmentLink(key: string) {
    return this.http.get<{ url: string }>(`${API_BASE}/api/Attachments/link/${key}`);
  }
  
  createInvite(conversationId: string) {
    return this.http.post<Invite>(`${API_BASE}/api/Conversations/${conversationId}/invite`, {});
  }

  revokeInvite(conversationId: string) {
    return this.http.delete<void>(`${API_BASE}/api/Conversations/${conversationId}/invite`);
  }

  previewInvite(token: string) {
    return this.http.get<InvitePreview>(
      `${API_BASE}/api/Conversations/invite/${encodeURIComponent(token)}`);
  }

  joinInvite(token: string) {
    return this.http.post<Conversation>(
      `${API_BASE}/api/Conversations/invite/${encodeURIComponent(token)}/join`, {});
  }
}