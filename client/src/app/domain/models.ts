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
  conversationId: string;
  from: string;
  text: string;
  sentAt: string;
  clientMessageId: string;
  attachment?: AttachmentInfo | null;
}

export interface MessagePage {
  items: ChatMessage[];
  nextCursor: string | null;
  hasMore: boolean;
}

export type ConversationKind = 'direct' | 'group';

export interface Conversation {
  id: string;
  kind: ConversationKind;
  title: string;
  members: string[];
  lastMessage: string;
  lastFrom: string;
  lastFromMe: boolean;
  sentAt: string | null;
  unread: number;
}

export interface ConversationView extends Conversation {
  online: boolean;
  subtitle: string;
}

export type ConnectionState = 'offline' | 'connecting' | 'online' | 'reconnecting';

export interface AttachmentInfo {
  key: string;
  fileName: string;
  contentType: string;
  size: number;
  isImage: boolean;
}

export interface UploadTicket {
  key: string;
  uploadUrl: string;
  contentType: string;
  expiresAt: string;
}
export interface Conversation {
  id: string;
  kind: ConversationKind;
  title: string;
  members: string[];
  createdBy: string;
  lastMessage: string;
  lastFrom: string;
  lastFromMe: boolean;
  sentAt: string | null;
  unread: number;
}

export interface Invite {
  token: string;
  createdAt: string;
}

export interface InvitePreview {
  id: string;
  name: string;
  memberCount: number;
  alreadyMember: boolean;
}
