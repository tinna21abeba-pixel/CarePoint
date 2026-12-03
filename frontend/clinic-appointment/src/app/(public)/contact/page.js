import fs from "node:fs";
import path from "node:path";
import Image from "next/image";
import { Clock, Mail, MapPin, Phone } from "lucide-react";
import Card from "@/components/ui/Card";
import Pill from "@/components/ui/Pill";
import Button from "@/components/ui/Button";

export const metadata = {
  title: "Contact Us | CarePoint Clinic",
};

export default function ContactPage() {
  const hasPhoto = fs.existsSync(
    path.join(process.cwd(), "public", "images", "contact-reception.jpg")
  );

  return (
    <main className="mx-auto max-w-6xl space-y-10 px-4 py-12 sm:px-6 lg:px-8">
      <div className="grid gap-8 lg:grid-cols-12 lg:items-center">
        <div className="space-y-4 lg:col-span-6">
          <Pill variant="soft">Reception &amp; Support</Pill>
          <h1 className="text-3xl font-extrabold tracking-tight text-navy sm:text-4xl">
            Get in Touch with CarePoint
          </h1>
          <p className="text-base leading-relaxed text-muted">
            Need help with an upcoming appointment, urgent schedule change within
            2 hours of your visit, or walk-in guidance? Reach our reception desk
            using the details below.
          </p>

          <Card padding="lg" className="rounded-3xl space-y-4">
            <div className="flex items-start gap-3">
              <MapPin className="mt-0.5 h-5 w-5 shrink-0 text-primary" aria-hidden="true" />
              <div>
                <p className="text-sm font-bold text-navy">Clinic Location</p>
                <p className="text-sm text-muted">
                  Bole Medhanialem, Addis Ababa, Ethiopia
                </p>
              </div>
            </div>

            <div className="flex items-start gap-3">
              <Phone className="mt-0.5 h-5 w-5 shrink-0 text-primary" aria-hidden="true" />
              <div>
                <p className="text-sm font-bold text-navy">Reception Desk</p>
                <p className="text-sm text-muted">+251 11 000 0000</p>
              </div>
            </div>

            <div className="flex items-start gap-3">
              <Mail className="mt-0.5 h-5 w-5 shrink-0 text-primary" aria-hidden="true" />
              <div>
                <p className="text-sm font-bold text-navy">Email</p>
                <p className="text-sm text-muted">care@carepointclinic.et</p>
              </div>
            </div>

            <div className="flex items-start gap-3">
              <Clock className="mt-0.5 h-5 w-5 shrink-0 text-primary" aria-hidden="true" />
              <div>
                <p className="text-sm font-bold text-navy">Clinic Hours</p>
                <p className="text-sm text-muted">
                  Monday – Saturday, 8:00 AM – 6:00 PM (Africa/Addis_Ababa)
                </p>
              </div>
            </div>
          </Card>

          <div className="flex flex-wrap gap-3 pt-2">
            <Button href="/doctors" variant="primary" size="md" rightArrow>
              Find a Doctor
            </Button>
            <Button href="/login" variant="secondary" size="md">
              Patient Sign In
            </Button>
          </div>
        </div>

        <div className="lg:col-span-6">
          {hasPhoto ? (
            <div className="relative h-80 w-full overflow-hidden rounded-3xl shadow-card sm:h-[420px]">
              <Image
                src="/images/contact-reception.jpg"
                alt="CarePoint Clinic reception desk"
                fill
                priority
                sizes="(max-width: 1024px) 100vw, 560px"
                className="object-cover"
              />
            </div>
          ) : (
            <div className="flex h-80 flex-col justify-center rounded-3xl border border-blue-100 bg-gradient-to-br from-sky-50 via-white to-sky-100 p-8 shadow-card sm:h-[420px]">
              <p className="text-xs font-bold uppercase tracking-wider text-primary">
                Same-Day Assistance
              </p>
              <h2 className="mt-2 text-2xl font-extrabold text-navy">
                Walk-In &amp; Reception Support
              </h2>
              <p className="mt-3 text-sm leading-relaxed text-muted">
                Patients arriving in person can register directly at the front
                desk. For changes less than 2 hours before an appointment, please
                call our reception team directly.
              </p>
            </div>
          )}
        </div>
      </div>
    </main>
  );
}
