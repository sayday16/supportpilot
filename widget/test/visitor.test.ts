import { beforeEach, describe, expect, it } from "vitest";
import { getVisitorId } from "../src/visitor";

describe("getVisitorId", () => {
  beforeEach(() => localStorage.clear());

  it("creates and reuses a visitor id", () => {
    const first = getVisitorId();
    const second = getVisitorId();

    expect(first).toMatch(/^[A-Za-z0-9_-]{8,64}$/);
    expect(second).toBe(first);
  });

  it("replaces an invalid stored value", () => {
    localStorage.setItem("supportpilot:visitor", "bad value!");

    expect(getVisitorId()).not.toBe("bad value!");
  });
});
