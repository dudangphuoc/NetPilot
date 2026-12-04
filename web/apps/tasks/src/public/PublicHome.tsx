import { useState, type ReactNode } from "react";
import { PublicDirectory } from "./PublicDirectory";

const HOME_PATH = /^\/projects\/?$/;

export function PublicHome({ login, fallback }: { login: ReactNode; fallback: ReactNode }) {
  const [signingIn, setSigningIn] = useState(false);
  if (!HOME_PATH.test(location.pathname)) return <>{fallback}</>;
  return signingIn ? <>{login}</> : <PublicDirectory onLogin={() => setSigningIn(true)} />;
}
