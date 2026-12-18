"use client";

import { useId, useRef, useState } from "react";
import { ImagePlus, Trash2, Upload } from "lucide-react";
import Button from "@/components/ui/Button";
import DoctorPhoto from "@/components/ui/DoctorPhoto";
import { uploadDoctorPhoto } from "@/lib/api/doctors";

const MAX_FILE_BYTES = 5 * 1024 * 1024;
const ACCEPTED_TYPES = ["image/jpeg", "image/jpg", "image/png", "image/webp"];
const ACCEPTED_EXT_REGEX = /\.(jpe?g|png|webp)$/i;

export default function DoctorPhotoField({
  label = "Doctor Photo",
  value = "",
  onChange,
  error,
}) {
  const inputId = useId();
  const fileInputRef = useRef(null);
  const [uploading, setUploading] = useState(false);
  const [uploadError, setUploadError] = useState("");
  const [showUrlInput, setShowUrlInput] = useState(false);

  const handleFileChange = async (event) => {
    const file = event.target.files?.[0];
    event.target.value = "";
    if (!file) return;

    setUploadError("");

    const isValidType = file.type
      ? ACCEPTED_TYPES.includes(file.type.toLowerCase())
      : ACCEPTED_EXT_REGEX.test(file.name || "");

    if (!isValidType) {
      setUploadError("Please choose a JPG, PNG, or WebP image.");
      return;
    }

    if (file.size > MAX_FILE_BYTES) {
      setUploadError("Photo must be 5 MB or smaller.");
      return;
    }

    setUploading(true);
    try {
      const result = await uploadDoctorPhoto(file);
      onChange?.(result?.photoUrl || "");
    } catch (err) {
      setUploadError(err?.message || "Failed to upload photo.");
    } finally {
      setUploading(false);
    }
  };

  const displayError = uploadError || error;

  return (
    <div className="space-y-2">
      <div className="flex items-center justify-between gap-2">
        <label htmlFor={inputId} className="block text-sm font-semibold text-navy">
          {label}
        </label>
        <button
          type="button"
          onClick={() => setShowUrlInput((prev) => !prev)}
          className="text-xs font-medium text-primary hover:text-bright"
        >
          {showUrlInput ? "Hide URL input" : "Use image URL instead"}
        </button>
      </div>

      <div className="flex flex-wrap items-center gap-4 rounded-xl border border-blue-100 bg-sky-50/40 p-3">
        <div className="relative h-16 w-16 shrink-0 overflow-hidden rounded-xl border border-blue-100 bg-white">
          <DoctorPhoto
            src={value}
            alt="Doctor photo preview"
            sizes="64px"
            onImageError={() =>
              setUploadError(
                "Could not load an image from this URL. Make sure it is a direct image link, or upload a photo from your PC."
              )
            }
          />
        </div>

        <div className="flex min-w-0 flex-1 flex-col gap-2">
          <div className="flex flex-wrap items-center gap-2">
            <input
              ref={fileInputRef}
              id={inputId}
              type="file"
              accept="image/jpeg,image/png,image/webp"
              onChange={handleFileChange}
              className="sr-only"
            />
            <Button
              type="button"
              variant="secondary"
              size="sm"
              loading={uploading}
              onClick={() => fileInputRef.current?.click()}
            >
              <span className="inline-flex items-center gap-1.5">
                {value ? (
                  <ImagePlus className="h-3.5 w-3.5" aria-hidden="true" />
                ) : (
                  <Upload className="h-3.5 w-3.5" aria-hidden="true" />
                )}
                <span>{value ? "Change Photo" : "Upload Photo"}</span>
              </span>
            </Button>

            {value && (
              <Button
                type="button"
                variant="ghost"
                size="sm"
                disabled={uploading}
                onClick={() => {
                  setUploadError("");
                  onChange?.("");
                }}
              >
                <span className="inline-flex items-center gap-1 text-danger">
                  <Trash2 className="h-3.5 w-3.5" aria-hidden="true" />
                  <span>Remove</span>
                </span>
              </Button>
            )}
          </div>

          <p className="text-xs text-muted">
            Choose a JPG, PNG, or WebP photo from your PC or gallery (max 5 MB).
          </p>
        </div>
      </div>

      {showUrlInput && (
        <input
          type="url"
          value={value || ""}
          onChange={(e) => {
            setUploadError("");
            onChange?.(e.target.value);
          }}
          placeholder="https://example.com/doctor-photo.jpg"
          className="w-full rounded-xl border border-blue-100 bg-white px-3.5 py-2 text-sm text-navy placeholder:text-slate-400 hover:border-blue-200"
        />
      )}

      {displayError && (
        <p role="alert" className="text-xs font-medium text-danger">
          {displayError}
        </p>
      )}
    </div>
  );
}
