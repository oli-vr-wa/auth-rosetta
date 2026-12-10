const BACKENDS: Record<string, string> = {
    "5001": ".NET",
    "5002": "NestJS",
    "5003": "Python",
    "5004": "Go",
    "5005": "Java",
};

/**
 * Determines the backend label for a given API URL.
 * @param apiUrl The URL of the API to determine the backend for.
 * @returns The label of the backend corresponding to the API URL, or "Unknown backend" if it cannot be determined.
 */
export function backendLabel(apiUrl: string | undefined): string {
    if (!apiUrl) return "Unknown backend";
    try {
        const url = new URL(apiUrl);
        return BACKENDS[url.port] ?? url.host;
    } catch {
        return "Unknown backend";
    }
}