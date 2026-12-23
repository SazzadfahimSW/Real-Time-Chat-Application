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

export interface ConversationDto {
  userName: string;
  lastMessage: string;
  lastFromMe: boolean;
  sentAt: string;
  unread: number;
}

export interface Conversation extends ConversationDto {
  online: boolean;
}

export type ConnectionState = 'offline' | 'connecting' | 'online' | 'reconnecting';