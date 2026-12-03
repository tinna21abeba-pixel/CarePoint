import Link from "next/link";
import Image from "next/image";
import Button from "@/components/ui/Button";

export default function NotFoundPage() {
  return (
    <main className="flex min-h-[calc(100vh-5rem)] items-center justify-center px-4 py-12">
      <div className="w-full max-w-md rounded-3xl border border-blue-100 bg-white p-8 text-center shadow-card">
        <Link href="/" className="inline-flex justify-center">
          <Image
            src="/images/logo-mark.png"
            alt="CarePoint"
            width={40}
            height={40}
            className="h-10 w-10"
          />
        </Link>
        <p className="mt-4 text-xs font-bold uppercase tracking-widest text-primary">
          404
        </p>
        <h1 className="mt-1 text-2xl font-extrabold text-navy">
          Page not found
        </h1>
        <p className="mt-2 text-sm text-muted">
          The page you are looking for does not exist or has been moved.
        </p>
        <div className="mt-6 flex flex-wrap justify-center gap-3">
          <Button href="/" variant="primary" size="md" rightArrow>
            Back to Home
          </Button>
          <Button href="/doctors" variant="secondary" size="md">
            Browse Doctors
          </Button>
        </div>
      </div>
    </main>
  );
}
