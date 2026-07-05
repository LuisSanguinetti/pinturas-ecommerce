'use client';

import { useRouter } from 'next/navigation';
import { AuthForm } from '../../components/AuthForm';

export default function LoginPage() {
  const router = useRouter();
  return (
    <div className="flex justify-center py-8">
      <AuthForm onDone={() => router.push('/')} />
    </div>
  );
}
