export const REALTIME_STATUS = {
  Connected: 'Connected',
  Disconnected: 'Disconnected',
} as const;

export type RealtimeStatus = (typeof REALTIME_STATUS)[keyof typeof REALTIME_STATUS];

export const REALTIME_STATUS_LABELS: Record<RealtimeStatus, string> = {
  [REALTIME_STATUS.Connected]: 'Real time · connected',
  [REALTIME_STATUS.Disconnected]: 'Real time · offline',
};
