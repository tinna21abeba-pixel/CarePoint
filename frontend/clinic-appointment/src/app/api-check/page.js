"use client";

import { useQuery } from "@tanstack/react-query";
import { getSpecialties } from "@/lib/api/specialties";
import { getDoctors } from "@/lib/api/doctors";

export default function ApiCheckPage() {
  const specialtiesQuery = useQuery({
    queryKey: ["api-check", "specialties"],
    queryFn: () => getSpecialties(),
  });

  const doctorsQuery = useQuery({
    queryKey: ["api-check", "doctors"],
    queryFn: () => getDoctors(),
  });

  return (
    <main className="mx-auto max-w-4xl space-y-6 p-8">
      <h1 className="text-2xl font-bold text-slate-900">API Proxy Check</h1>

      <section className="rounded-xl border border-slate-200 bg-white p-4">
        <h2 className="text-lg font-semibold text-slate-800">
          GET /api/specialties
        </h2>
        {specialtiesQuery.isLoading && (
          <p className="mt-2 text-sm text-slate-500">Loading specialties...</p>
        )}
        {specialtiesQuery.isError && (
          <pre className="mt-2 overflow-x-auto rounded bg-red-50 p-3 text-xs text-red-700">
            {JSON.stringify(
              {
                status: specialtiesQuery.error?.status,
                message: specialtiesQuery.error?.message,
                fieldErrors: specialtiesQuery.error?.fieldErrors,
              },
              null,
              2
            )}
          </pre>
        )}
        {specialtiesQuery.isSuccess && (
          <pre className="mt-2 overflow-x-auto rounded bg-slate-50 p-3 text-xs text-slate-800">
            {JSON.stringify(specialtiesQuery.data, null, 2)}
          </pre>
        )}
      </section>

      <section className="rounded-xl border border-slate-200 bg-white p-4">
        <h2 className="text-lg font-semibold text-slate-800">
          GET /api/doctors
        </h2>
        {doctorsQuery.isLoading && (
          <p className="mt-2 text-sm text-slate-500">Loading doctors...</p>
        )}
        {doctorsQuery.isError && (
          <pre className="mt-2 overflow-x-auto rounded bg-red-50 p-3 text-xs text-red-700">
            {JSON.stringify(
              {
                status: doctorsQuery.error?.status,
                message: doctorsQuery.error?.message,
                fieldErrors: doctorsQuery.error?.fieldErrors,
              },
              null,
              2
            )}
          </pre>
        )}
        {doctorsQuery.isSuccess && (
          <pre className="mt-2 overflow-x-auto rounded bg-slate-50 p-3 text-xs text-slate-800">
            {JSON.stringify(doctorsQuery.data, null, 2)}
          </pre>
        )}
      </section>
    </main>
  );
}
