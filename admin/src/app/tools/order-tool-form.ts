import { OrderLookup, SaveOrderStatusTool, ToolCallStatus } from '../core/api.models';

export interface OrderToolFormValue {
  endpoint: string;
  apiKey: string;
  isEnabled: boolean;
}

export function toSaveRequest(
  value: OrderToolFormValue,
  clearApiKey: boolean,
): SaveOrderStatusTool {
  const apiKey = value.apiKey.trim();
  return {
    endpoint: value.endpoint.trim(),
    apiKey: clearApiKey ? '' : apiKey.length > 0 ? apiKey : null,
    isEnabled: value.isEnabled,
  };
}

const statusText: Record<ToolCallStatus, string> = {
  Succeeded: 'Order found',
  NotFound: 'Order not found',
  InvalidArguments: 'Invalid order number',
  Failed: 'Request failed',
  TimedOut: 'Request timed out',
};

export function describeLookup(result: OrderLookup): string {
  const http = result.httpStatusCode ? ` (HTTP ${result.httpStatusCode})` : '';
  return `${statusText[result.status]}${http}`;
}

export function describeStatus(status: ToolCallStatus): string {
  return statusText[status];
}
