export type Payload = Record<string, unknown>;

export type ActionHandler = (payload: Payload) => Promise<unknown> | unknown;

export type QueryHandler = (payload: Payload) => unknown;

export interface ModuleAdapter {
  readonly actions: Record<string, ActionHandler>;
  readonly queries?: Record<string, QueryHandler>;
}

export type EventEmitter = (code: number, payload: unknown) => void;

export interface PlatformAdapter {
  readonly name: string;
  readonly modules: Record<string, ModuleAdapter>;
  bind(emit: EventEmitter): void;
  watchHiding?(notify: () => void): void;
  whenReady?(): Promise<unknown>;
}

export const ResultCode = {
  Ok: 0,
  Unavailable: 1,
  InvalidParameters: 2,
  SizeLimit: 3,
  Cancelled: 4,
  Unknown: 5,
  UnknownAction: 6,
} as const;

export const EventCode = {
  Pause: 1,
  Resume: 2,
  MuteChanged: 3,
  FocusChanged: 4,
  PageHiding: 5,
} as const;

export const ResultNames: Record<string, number> = {
  unavailable: ResultCode.Unavailable,
  invalidParameters: ResultCode.InvalidParameters,
  cancelled: ResultCode.Cancelled,
};

export class BridgeError extends Error {
  public readonly code: number;

  public constructor(code: number, message: string) {
    super(message);
    this.code = code;
  }
}
