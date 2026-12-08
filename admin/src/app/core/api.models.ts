export interface AuthTokens {
  accessToken: string;
  accessTokenExpiresAt: string;
  refreshToken: string;
  refreshTokenExpiresAt: string;
}

export interface CurrentUser {
  userId: string;
  tenantId: string;
  email: string;
  role: string;
}

export type DocumentStatus = 'Pending' | 'Processing' | 'Ready' | 'Failed';

export interface DocumentItem {
  id: string;
  fileName: string;
  contentType: string;
  sizeBytes: number;
  status: DocumentStatus;
  error: string | null;
  uploadedAt: string;
  processedAt: string | null;
}

export interface SiteKey {
  id: string;
  name: string;
  publicKey: string;
  allowedOrigins: string[];
  isActive: boolean;
  createdAt: string;
  revokedAt: string | null;
}

export interface Conversation {
  id: string;
  title: string;
  createdAt: string;
  updatedAt: string;
  inputTokens: number;
  outputTokens: number;
  siteKeyId: string | null;
  visitorId: string | null;
}

export interface MessageSource {
  number: number;
  documentId: string;
  fileName: string;
  chunkIndex: number;
  score: number;
}

export interface ConversationMessage {
  id: string;
  role: 'User' | 'Assistant';
  content: string;
  sources: MessageSource[];
  inputTokens: number;
  outputTokens: number;
  createdAt: string;
}

export interface DailyUsage {
  date: string;
  questions: number;
  inputTokens: number;
  outputTokens: number;
  estimatedCost: number;
}

export interface UsageSummary {
  from: string;
  to: string;
  conversations: number;
  questions: number;
  inputTokens: number;
  outputTokens: number;
  estimatedCost: number;
  currency: string;
  month: MonthlyTokenUsage;
  days: DailyUsage[];
}

export interface MonthlyTokenUsage {
  start: string;
  limit: number;
  used: number;
}

export interface OrderStatusTool {
  isConfigured: boolean;
  endpoint: string | null;
  hasApiKey: boolean;
  isEnabled: boolean;
  updatedAt: string | null;
}

export interface SaveOrderStatusTool {
  endpoint: string;
  apiKey: string | null;
  isEnabled: boolean;
}

export interface OrderStatus {
  orderNumber: string;
  status: string;
  updatedAt: string | null;
  estimatedDelivery: string | null;
  carrier: string | null;
  trackingNumber: string | null;
}

export type ToolCallStatus = 'Succeeded' | 'NotFound' | 'InvalidArguments' | 'Failed' | 'TimedOut';

export interface OrderLookup {
  status: ToolCallStatus;
  httpStatusCode: number | null;
  order: OrderStatus | null;
}

export interface ToolCall {
  id: string;
  name: string;
  arguments: string;
  status: ToolCallStatus;
  httpStatusCode: number | null;
  durationMs: number;
  createdAt: string;
}
