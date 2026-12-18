import { NextResponse } from "next/server";
import { readFile } from "node:fs/promises";
import path from "node:path";

const SAFE_FILENAME_REGEX = /^[a-f0-9]+\.(jpg|jpeg|png|webp)$/i;

const CONTENT_TYPE_BY_EXT = {
  ".jpg": "image/jpeg",
  ".jpeg": "image/jpeg",
  ".png": "image/png",
  ".webp": "image/webp",
};

export async function GET(_request, context) {
  const params = await context.params;
  const filename = params?.filename || "";

  if (!SAFE_FILENAME_REGEX.test(filename)) {
    return NextResponse.json({ message: "Not found." }, { status: 404 });
  }

  const uploadsDir = path.resolve(process.cwd(), "uploads", "doctors");
  const filePath = path.resolve(uploadsDir, filename);

  if (!filePath.startsWith(`${uploadsDir}${path.sep}`)) {
    return NextResponse.json({ message: "Not found." }, { status: 404 });
  }

  try {
    const data = await readFile(filePath);
    const ext = path.extname(filename).toLowerCase();
    return new NextResponse(data, {
      status: 200,
      headers: {
        "Content-Type": CONTENT_TYPE_BY_EXT[ext] || "application/octet-stream",
        "Cache-Control": "public, max-age=31536000, immutable",
      },
    });
  } catch {
    return NextResponse.json({ message: "Not found." }, { status: 404 });
  }
}
