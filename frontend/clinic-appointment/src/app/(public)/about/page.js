import fs from "node:fs";
import path from "node:path";
import Image from "next/image";
import { ShieldCheck, Stethoscope, Users } from "lucide-react";
import Card from "@/components/ui/Card";
import Pill from "@/components/ui/Pill";
import Button from "@/components/ui/Button";

export const metadata = {
  title: "About Us | CarePoint Clinic",
};

const PILLARS = [
  {
    icon: Stethoscope,
    title: "Specialist-Led Care",
    description:
      "Experienced physicians across key medical departments collaborating around each patient.",
  },
  {
    icon: ShieldCheck,
    title: "Private & Reliable Records",
    description:
      "Role-protected appointment workflows and clinical visit notes accessible only to you and your treating doctor.",
  },
  {
    icon: Users,
    title: "Built for Families",
    description:
      "Manage appointments for yourself and your dependents in one unified patient portal.",
  },
];

export default function AboutPage() {
  const hasBanner = fs.existsSync(
    path.join(process.cwd(), "public", "images", "about-clinic.jpg")
  );

  return (
    <main className="mx-auto max-w-6xl space-y-10 px-4 py-12 sm:px-6 lg:px-8">
      <section className="overflow-hidden rounded-3xl border border-blue-100 bg-white shadow-card">
        {hasBanner && (
          <div className="relative h-56 w-full sm:h-72">
            <Image
              src="/images/about-clinic.jpg"
              alt="CarePoint Clinic facility"
              fill
              priority
              sizes="(max-width: 1024px) 100vw, 1152px"
              className="object-cover"
            />
          </div>
        )}
        <div className="bg-gradient-to-br from-white via-sky-50/70 to-sky-100/70 p-8 sm:p-10">
          <Pill variant="soft">About CarePoint</Pill>
          <h1 className="mt-4 text-3xl font-extrabold tracking-tight text-navy sm:text-4xl">
            Accessible Healthcare, Organized Around Your Time
          </h1>
          <p className="mt-3 max-w-3xl text-base leading-relaxed text-muted">
            CarePoint Clinic Management connects patients, physicians, and front
            desk staff with transparent scheduling, real-time slot availability,
            and clear visit records in clinic local time.
          </p>
          <div className="mt-6 flex flex-wrap gap-3">
            <Button href="/doctors" variant="primary" size="md" rightArrow>
              Browse Our Doctors
            </Button>
            <Button href="/services" variant="secondary" size="md">
              Explore Services
            </Button>
          </div>
        </div>
      </section>

      <section className="grid gap-6 md:grid-cols-3">
        {PILLARS.map((item) => {
          const Icon = item.icon;
          return (
            <Card key={item.title} padding="lg" className="rounded-3xl">
              <div className="flex h-12 w-12 items-center justify-center rounded-2xl bg-sky-100 text-primary">
                <Icon className="h-6 w-6" aria-hidden="true" />
              </div>
              <h2 className="mt-4 text-lg font-bold text-navy">{item.title}</h2>
              <p className="mt-2 text-sm leading-relaxed text-muted">
                {item.description}
              </p>
            </Card>
          );
        })}
      </section>
    </main>
  );
}
