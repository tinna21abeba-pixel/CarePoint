import { Suspense } from "react";
import BookingWizard from "@/components/booking/BookingWizard";
import Skeleton from "@/components/ui/Skeleton";

export const metadata = {
  title: "Book Appointment | CarePoint Clinic",
};

export default function PatientBookPage() {
  return (
    <Suspense fallback={<Skeleton className="mx-auto h-96 max-w-3xl rounded-3xl" />}>
      <BookingWizard mode="patient" />
    </Suspense>
  );
}
