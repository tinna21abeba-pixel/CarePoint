import { describe, expect, it } from "vitest";
import { render, screen } from "@testing-library/react";
import DoctorPhoto from "../DoctorPhoto";

describe("DoctorPhoto", () => {
  it("renders real image URLs directly and handles incomplete URLs without throwing", () => {
    const { rerender } = render(
      <DoctorPhoto
        src="http://localhost:3000/api/uploads/doctors/abc123.png"
        alt="Dr. Samuel"
      />
    );
    const img = screen.getByAltText("Dr. Samuel");
    expect(img.getAttribute("src")).toBe(
      "http://localhost:3000/api/uploads/doctors/abc123.png"
    );

    rerender(<DoctorPhoto src="https://" alt="Dr. Samuel" />);
    const fallbackImg = screen.getByAltText("Dr. Samuel");
    expect(fallbackImg.getAttribute("src")).toContain("doctor-placeholder");
  });
});
