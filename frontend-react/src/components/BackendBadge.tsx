import { backendLabel } from "../api/backend";

export default function BackendBadge() {
    return (
        <div className="fixed bottom-3 right-3 rounded-full bg-slate-800 px-3 py-1 text-xs font-medium text-white shadow">
            Backend: {backendLabel(import.meta.env.VITE_API_URL)}
        </div>
    );
}