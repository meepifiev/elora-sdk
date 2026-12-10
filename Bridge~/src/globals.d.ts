declare const Module: {
  EloraSDK?: unknown;
  EloraSDKBridges?: Record<string, unknown>;
  EloraSDKExtensions?: Record<string, unknown>;
  [key: string]: unknown;
};

declare function _malloc(size: number): number;
declare function _free(pointer: number): void;
declare function lengthBytesUTF8(text: string): number;
declare function stringToUTF8(text: string, pointer: number, maximumBytes: number): void;
declare function dynCall(signature: string, pointer: number, values: unknown[]): unknown;
declare function getWasmTableEntry(pointer: number): ((...values: unknown[]) => unknown) | undefined;
declare const wasmTable: { get(pointer: number): ((...values: unknown[]) => unknown) | undefined } | undefined;
