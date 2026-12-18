import { lazy, StrictMode, Suspense } from 'react';
import { createRoot } from 'react-dom/client';
import App from './App';
import './styles.css';

// Private surfaces load separately, so public visitors never download them.
const AdminApp = lazy(() => import('./admin/AdminApp'));
const OpsApp = lazy(() => import('./ops/OpsApp'));
const isAdmin = /^\/admin\/?$/.test(location.pathname);
const isOps =
  /^\/ops-console(\/|$)/.test(location.pathname) ||
  /^(admin|poweruser|status)\./i.test(location.hostname);
// Going back to the search puts the visitor where they were in the list (App restores it once the list has drawn).
if ('scrollRestoration' in history) history.scrollRestoration = 'manual';

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    {isAdmin ? (
      <Suspense fallback={null}><AdminApp /></Suspense>
    ) : isOps ? (
      <Suspense fallback={null}><OpsApp /></Suspense>
    ) : (
      <App />
    )}
  </StrictMode>,
);
