import { NextResponse } from "next/server";
import { mkdir, writeFile } from "node:fs/promises";
import path from "node:path";
import crypto from "node:crypto";

const MAX_PHOTO_BYTES = 5 * 1024 * 1024;
const ALLOWED_EXTENSIONS = new Set([".jpg", ".jpeg", ".png", ".webp"]);
const ALLOWED_MIME_TYPES = new Set([
  "image/jpeg",
  "image/jpg",
  "image/png",
  "image/webp",
]);

function inferExtension(file) {
  const rawExt = path.extname(file.name || "").toLowerCase();
  if (ALLOWED_EXTENSIONS.has(rawExt)) {
    return rawExt;
  }

  switch ((file.type || "").toLowerCase()) {
    case "image/jpeg":
    case "image/jpg":
      return ".jpg";
    case "image/png":
      return ".png";
    case "image/webp":
      return ".webp";
    default:
      return "";
  }
}

export async function POST(request) {
  const cookieHeader = request.headers.get("cookie") || "";
  if (!cookieHeader.includes("clinic_auth_token=")) {
    return NextResponse.json(
      { message: "Authentication is required." },
      { status: 401 }
    );
  }

  const backendUrl = process.env.BACKEND_URL || "http://localhost:5256";
  try {
    const authRes = await fetch(`${backendUrl}/api/auth/me`, {
      method: "GET",
      headers: {
        Accept: "application/json",
        Cookie: cookieHeader,
      },
      cache: "no-store",
    });

    if (!authRes.ok) {
      return NextResponse.json(
        { message: "Authentication is required." },
        { status: 401 }
      );
    }

    const user = await authRes.json();
    if (user?.role !== "Admin" && user?.role !== "Doctor") {
      return NextResponse.json(
        { message: "You do not have permission to upload doctor photos." },
        { status: 403 }
      );
    }
  } catch {
    return NextResponse.json(
      { message: "Unable to verify session with the backend server." },
      { status: 502 }
    );
  }

  let formData;
  try {
    formData = await request.formData();
  } catch {
    return NextResponse.json(
      { message: "Invalid upload payload." },
      { status: 400 }
    );
  }

  const file = formData.get("file");
  if (!file || typeof file === "string" || typeof file.arrayBuffer !== "function") {
    return NextResponse.json(
      { message: "Please choose an image file to upload." },
      { status: 400 }
    );
  }

  if (file.size === 0) {
    return NextResponse.json(
      { message: "The selected image file is empty." },
      { status: 400 }
    );
  }

  if (file.size > MAX_PHOTO_BYTES) {
    return NextResponse.json(
      { message: "Photo must be 5 MB or smaller." },
      { status: 400 }
    );
  }

  const mime = (file.type || "").toLowerCase();
  const ext = inferExtension(file);
  const mimeAllowed =
    !mime || mime === "application/octet-stream" || ALLOWED_MIME_TYPES.has(mime);

  if (!ext || !mimeAllowed) {
    return NextResponse.json(
      { message: "Only JPG, PNG, and WebP images are supported." },
      { status: 400 }
    );
  }

  const uploadsDir = path.join(process.cwd(), "uploads", "doctors");
  await mkdir(uploadsDir, { recursive: true });

  const fileName = `${crypto.randomUUID().replace(/-/g, "")}${ext}`;
  const targetPath = path.join(uploadsDir, fileName);
  const buffer = Buffer.from(await file.arrayBuffer());
  await writeFile(targetPath, buffer);

  const host =
    request.headers.get("x-forwarded-host") ||
    request.headers.get("host") ||
    "localhost:3000";
  const proto =
    request.headers.get("x-forwarded-proto") ||
    (host.startsWith("localhost") || host.startsWith("127.0.0.1")
      ? "http"
      : "https");

  return NextResponse.json({
    photoUrl: `${proto}://${host}/api/uploads/doctors/${fileName}`,
  });
}
