"use client";

import { SignInForm } from "@/components/auth/AuthForms";
import { Suspense } from "react";

export default function SignInPage() {
  return (
    <Suspense>
      <SignInForm />
    </Suspense>
  );
}
