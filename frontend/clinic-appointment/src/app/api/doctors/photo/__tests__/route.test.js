// @vitest-environment node
import { describe, expect, it, vi, afterEach } from "vitest";
import { rm } from "node:fs/promises";
import path from "node:path";
import { POST as uploadPhoto } from "../route";
import { GET as getUploadedPhoto } from "../../../uploads/doctors/[filename]/route";

const uploadedFiles = [];

afterEach(async () => {
  vi.restoreAllMocks();
  while (uploadedFiles.length > 0) {
    const filePath = uploadedFiles.pop();
    await rm(filePath, { force: true });
  }
});

describe("Doctor photo upload and serving routes", () => {
  it("rejects unauthenticated requests with 401", async () => {
    const req = new Request("http://localhost:3000/api/doctors/photo", {
      method: "POST",
    });

    const res = await uploadPhoto(req);
    expect(res.status).toBe(401);
  });

  it("rejects non-admin/non-doctor users with 403", async () => {
    vi.spyOn(globalThis, "fetch").mockResolvedValueOnce(
      new Response(JSON.stringify({ role: "Patient" }), {
        status: 200,
        headers: { "Content-Type": "application/json" },
      })
    );

    const req = new Request("http://localhost:3000/api/doctors/photo", {
      method: "POST",
      headers: { cookie: "clinic_auth_token=patient-jwt" },
    });

    const res = await uploadPhoto(req);
    expect(res.status).toBe(403);
  });

  it("uploads an image as Admin and serves it back", async () => {
    vi.spyOn(globalThis, "fetch").mockResolvedValueOnce(
      new Response(JSON.stringify({ role: "Admin" }), {
        status: 200,
        headers: { "Content-Type": "application/json" },
      })
    );

    const pngBytes = new Uint8Array([0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a]);
    const form = new FormData();
    form.append("file", new File([pngBytes], "samuel.png", { type: "image/png" }));

    const req = new Request("http://localhost:3000/api/doctors/photo", {
      method: "POST",
      headers: {
        cookie: "clinic_auth_token=admin-jwt",
        host: "localhost:3000",
      },
      body: form,
    });

    const res = await uploadPhoto(req);
    expect(res.status).toBe(200);
    const body = await res.json();
    expect(body.photoUrl).toMatch(
      /^http:\/\/localhost:3000\/api\/uploads\/doctors\/[a-f0-9]+\.png$/
    );

    const filename = body.photoUrl.split("/").pop();
    uploadedFiles.push(path.join(process.cwd(), "uploads", "doctors", filename));

    const getRes = await getUploadedPhoto(new Request(body.photoUrl), {
      params: Promise.resolve({ filename }),
    });
    expect(getRes.status).toBe(200);
    expect(getRes.headers.get("Content-Type")).toBe("image/png");
    const servedBytes = new Uint8Array(await getRes.arrayBuffer());
    expect(servedBytes).toEqual(pngBytes);
  });
});
