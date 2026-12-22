export interface Tokens {
  accessToken: string;
  refreshToken: string;
}

export interface UserResponse {
  id: string | null;
  userName: string | null;
  dateOfBirth: string;
  email: string | null;
}

export interface RegisterRequest {
  userName: string;
  password: string;
  dateOfBirth: string;
  email: string;
}

export interface ChatMessage {
  id: string | null;
  from: string;
  to: string;
  text: string;
  sentAt: string;
  clientMessageId: string;
}

export interface MessagePage {
  items: ChatMessage[];
  nextCursor: string | null;
  hasMore: boolean;
}

export type ConnectionState = 'offline' | 'connecting' | 'online' | 'reconnecting';

export interface Contact {
  userName: string;
  online: boolean;
  unread: number;
}