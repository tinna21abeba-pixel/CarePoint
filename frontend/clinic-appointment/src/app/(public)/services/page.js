import fs from "node:fs";
import path from "node:path";
import Image from "next/image";
import Pill from "@/components/ui/Pill";
import ServicesListClient from "@/features/services/ServicesListClient";

export const metadata = {
  title: "Services & Specialties | CarePoint Clinic",
};

export default function ServicesPage() {
  const hasBanner = fs.existsSync(
    path.join(process.cwd(), "public", "images", "services-banner.jpg")
  );

  return (
    <main className="mx-auto max-w-7xl space-y-10 px-4 py-12 sm:px-6 lg:px-8">
      <section className="overflow-hidden rounded-3xl border border-blue-100 bg-white shadow-card">
        {hasBanner && (
          <div className="relative h-48 w-full sm:h-64">
            <Image
              src="/images/services-banner.jpg"
              alt="CarePoint medical services"
              fill
              priority
              sizes="(max-width: 1280px) 100vw, 1280px"
              className="object-cover"
            />
          </div>
        )}
        <div className="bg-gradient-to-br from-white via-sky-50/70 to-sky-100/70 p-8 sm:p-10">
          <Pill variant="soft">Clinical Departments</Pill>
          <h1 className="mt-4 text-3xl font-extrabold tracking-tight text-navy sm:text-4xl">
            Our Medical Services
          </h1>
          <p className="mt-3 max-w-2xl text-base text-muted">
            Explore our active medical specialties and connect directly with
            available clinic physicians.
          </p>
        </div>
      </section>

      <ServicesListClient />
    </main>
  );
}
