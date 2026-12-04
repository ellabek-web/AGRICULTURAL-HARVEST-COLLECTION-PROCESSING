import assert from "node:assert/strict";
import test from "node:test";
import {
  apiFetch,
  getStoredToken,
  setStoredToken,
  UNAUTHORIZED_EVENT,
} from "./api.ts";

class MemoryStorage {
  values = new Map();

  get length() {
    return this.values.size;
  }

  clear() {
    this.values.clear();
  }

  getItem(key) {
    return this.values.get(key) ?? null;
  }

  key(index) {
    return [...this.values.keys()][index] ?? null;
  }

  removeItem(key) {
    this.values.delete(key);
  }

  setItem(key, value) {
    this.values.set(key, value);
  }
}

function configureBrowserGlobals() {
  globalThis.window = new EventTarget();
  globalThis.localStorage = new MemoryStorage();
}

test("401 clears an expired token and announces an unauthorized session", async () => {
  configureBrowserGlobals();
  setStoredToken("expired-token");
  let eventCount = 0;
  window.addEventListener(UNAUTHORIZED_EVENT, () => eventCount++);
  globalThis.fetch = async () =>
    new Response(JSON.stringify({ message: "Unauthorized" }), {
      status: 401,
      headers: { "Content-Type": "application/json" },
    });

  await assert.rejects(apiFetch("/auth/me"), (error) => error.status === 401);
  assert.equal(getStoredToken(), null);
  assert.equal(eventCount, 1);
});

test("anonymous failed login does not announce session expiration", async () => {
  configureBrowserGlobals();
  let eventCount = 0;
  window.addEventListener(UNAUTHORIZED_EVENT, () => eventCount++);
  globalThis.fetch = async () =>
    new Response(JSON.stringify({ message: "Invalid credentials" }), {
      status: 401,
      headers: { "Content-Type": "application/json" },
    });

  await assert.rejects(apiFetch("/auth/login"), (error) => error.status === 401);
  assert.equal(eventCount, 0);
});
