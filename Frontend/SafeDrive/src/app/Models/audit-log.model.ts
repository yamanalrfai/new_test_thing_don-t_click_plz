export interface AuditLogEntry {
  id: number;
  userId: number;
  userName?: string;
  action: string;
  entityName: string;
  entityId: number | null;
  details: string | null;
  timestamp: string;
}

export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  pageNumber: number;
  pageSize: number;
  totalPages: number;
}

export interface AuditFilter {
  userId?: number | null;
  action?: string | null;
  fromDate?: string | null;
  toDate?: string | null;
  pageNumber: number;
  pageSize: number;
}