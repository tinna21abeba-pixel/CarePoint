"use client";

import { useState } from "react";
import { ShieldCheck } from "lucide-react";
import Button from "@/components/ui/Button";
import Pill from "@/components/ui/Pill";
import Card from "@/components/ui/Card";
import Input from "@/components/ui/Input";
import Select from "@/components/ui/Select";
import Textarea from "@/components/ui/Textarea";
import Modal from "@/components/ui/Modal";
import { useToast } from "@/components/ui/Toast";
import Spinner from "@/components/ui/Spinner";
import Skeleton from "@/components/ui/Skeleton";
import EmptyState from "@/components/ui/EmptyState";
import ErrorState from "@/components/ui/ErrorState";
import StatusBadge from "@/components/ui/StatusBadge";
import Pagination from "@/components/ui/Pagination";

export default function DesignTestPage() {
  const [modalOpen, setModalOpen] = useState(false);
  const [page, setPage] = useState(2);
  const toast = useToast();

  return (
    <main className="mx-auto max-w-6xl space-y-10 px-4 py-12 sm:px-6">
      <header className="space-y-2">
        <Pill>
          <ShieldCheck className="h-4 w-4 text-primary" aria-hidden="true" />
          <span>CarePoint UI Kit</span>
        </Pill>
        <h1 className="text-3xl font-extrabold tracking-tight text-navy sm:text-4xl">
          Design System Showcase
        </h1>
        <p className="max-w-2xl text-sm text-muted">
          Visual reference for CarePoint colors, typography, shadows, form
          controls, feedback primitives, and status badges.
        </p>
      </header>

      <Card>
        <h2 className="text-lg font-bold text-navy">Color Tokens</h2>
        <div className="mt-4 grid grid-cols-2 gap-3 sm:grid-cols-4 md:grid-cols-8">
          {[
            { name: "primary", cls: "bg-primary text-white" },
            { name: "bright", cls: "bg-bright text-white" },
            { name: "navy", cls: "bg-navy text-white" },
            { name: "muted", cls: "bg-muted text-white" },
            { name: "sky-50", cls: "bg-sky-50 text-navy border border-blue-100" },
            { name: "sky-100", cls: "bg-sky-100 text-navy" },
            { name: "danger", cls: "bg-danger text-white" },
            { name: "star", cls: "bg-star text-navy" },
          ].map((c) => (
            <div
              key={c.name}
              className={`rounded-xl p-3 text-center text-xs font-semibold ${c.cls}`}
            >
              {c.name}
            </div>
          ))}
        </div>
      </Card>

      <Card>
        <h2 className="text-lg font-bold text-navy">Buttons &amp; Pills</h2>
        <div className="mt-4 flex flex-wrap items-center gap-3">
          <Button variant="primary" rightArrow>
            Book Appointment
          </Button>
          <Button variant="secondary">Secondary</Button>
          <Button variant="ghost">Ghost</Button>
          <Button variant="danger">Cancel Visit</Button>
          <Button variant="primary" size="sm">
            Small
          </Button>
          <Button variant="primary" size="lg" rightArrow>
            Large CTA
          </Button>
          <Button variant="primary" loading>
            Saving
          </Button>
        </div>
        
      </Card>

      <Card>
        <h2 className="text-lg font-bold text-navy">Form Controls</h2>
        <div className="mt-4 grid gap-5 md:grid-cols-2">
          <Input
            label="Full Name"
            placeholder="Abebe Bikila"
            hint="Enter the patient's legal name"
            required
          />
          <Input
            label="Email Address"
            type="email"
            defaultValue="invalid-email"
            error="Please enter a valid email address."
            required
          />
          <Select label="Medical Specialty" defaultValue="">
            <option value="" disabled>
              Select a specialty
            </option>
            <option value="cardiology">Cardiology</option>
            <option value="pediatrics">Pediatrics</option>
          </Select>
          <Select
            label="Preferred Time"
            error="Please choose a time slot."
            defaultValue=""
          >
            <option value="">Choose slot...</option>
          </Select>
          <div className="md:col-span-2">
            <Textarea
              label="Visit Reason"
              placeholder="Briefly describe your symptoms or reason for visit"
              hint="Optional, up to 500 characters"
            />
          </div>
        </div>
      </Card>

      <Card>
        <h2 className="text-lg font-bold text-navy">
          Status Badges &amp; Interactive Overlays
        </h2>
        <div className="mt-4 flex flex-wrap items-center gap-2.5">
          <StatusBadge status="Confirmed" />
          <StatusBadge status="CheckedIn" />
          <StatusBadge status="Completed" />
          <StatusBadge status="Cancelled" />
          <StatusBadge status="NoShow" />
        </div>
        <div className="mt-6 flex flex-wrap items-center gap-3">
          <Button variant="primary" onClick={() => setModalOpen(true)}>
            Open Focus-Trapped Modal
          </Button>
          <Button
            variant="secondary"
            onClick={() =>
              toast.success("Your appointment slot has been reserved.")
            }
          >
            Success Toast
          </Button>
          <Button
            variant="secondary"
            onClick={() =>
              toast.error("Unable to cancel within 2 hours of visit.")
            }
          >
            Error Toast
          </Button>
          <Button
            variant="ghost"
            onClick={() => toast.info("Reminder scheduled 24 hours prior.")}
          >
            Info Toast
          </Button>
        </div>
      </Card>

      <div className="grid gap-6 md:grid-cols-2">
        <Card>
          <h2 className="text-lg font-bold text-navy">
            Loading &amp; Empty States
          </h2>
          <div className="mt-4 flex items-center gap-4">
            <Spinner size="sm" />
            <Spinner size="md" />
            <Spinner size="lg" />
          </div>
          <div className="mt-4 space-y-2.5">
            <Skeleton className="h-5 w-2/3" />
            <Skeleton className="h-4 w-full" />
            <Skeleton className="h-4 w-4/5" />
          </div>
          <div className="mt-5">
            <EmptyState
              title="No appointments found"
              description="Book your first visit with one of our clinic specialists."
              action={
                <Button size="sm" rightArrow>
                  Book Appointment
                </Button>
              }
            />
          </div>
        </Card>

        <Card>
          <h2 className="text-lg font-bold text-navy">
            Error State &amp; Pagination
          </h2>
          <div className="mt-4">
            <ErrorState
              message="Could not reach the CarePoint server."
              onRetry={() => toast.info("Retrying request...")}
            />
          </div>
          <div className="mt-6 border-t border-blue-100 pt-5">
            <Pagination
              page={page}
              pageSize={10}
              totalCount={47}
              onPageChange={setPage}
            />
          </div>
        </Card>
      </div>

      <Modal
        open={modalOpen}
        onClose={() => setModalOpen(false)}
        title="Confirm Appointment Details"
      >
        <p className="text-sm text-muted">
          Press Escape or click the close button to exit. Keyboard focus stays
          trapped inside this modal while open.
        </p>
        <div className="mt-5 flex justify-end gap-2.5">
          <Button variant="ghost" onClick={() => setModalOpen(false)}>
            Cancel
          </Button>
          <Button
            variant="primary"
            onClick={() => {
              setModalOpen(false);
              toast.success("Confirmed!");
            }}
          >
            Confirm
          </Button>
        </div>
      </Modal>
    </main>
  );
}
