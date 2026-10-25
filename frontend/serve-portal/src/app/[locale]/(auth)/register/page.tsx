"use client";

import { RegisterForm } from "@/components/auth/AuthForms";
import { Suspense } from "react";

export default function RegisterPage() {
  return (
    <Suspense>
      <RegisterForm />
    </Suspense>
  );
}
