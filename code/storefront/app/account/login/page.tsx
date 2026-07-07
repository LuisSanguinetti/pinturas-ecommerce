'use client';

import { Suspense } from 'react';
import { useRouter, useSearchParams } from 'next/navigation';
import { AuthForm } from '../../components/AuthForm';

function LoginInner() {
  const router = useRouter();
  const searchParams = useSearchParams();
  // Only allow same-site relative paths so returnTo can't be an open redirect.
  const rawReturn = searchParams.get('returnTo') ?? '/';
  const returnTo = rawReturn.startsWith('/') && !rawReturn.startsWith('//') ? rawReturn : '/';

  return (
    <div className="flex justify-center py-8">
      <AuthForm onDone={() => router.push(returnTo)} />
    </div>
  );
}

export default function LoginPage() {
  return (
    <Suspense>
      <LoginInner />
    </Suspense>
  );
}
