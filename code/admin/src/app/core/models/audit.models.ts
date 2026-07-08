export interface AuditLog {
  id: string;
  timestamp: string;
  actorCustomerId: string | null;
  actorEmail: string | null;
  method: string;
  path: string;
  statusCode: number;
  actorIp: string | null;
  correlationId: string | null;
}
