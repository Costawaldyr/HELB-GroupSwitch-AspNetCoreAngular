// Saves a file returned by the API (export CSV/PDF) in the browser's downloads.
export function downloadFile(file: Blob, fileName: string): void {
  const url = URL.createObjectURL(file);
  const link = document.createElement('a');
  link.href = url;
  link.download = fileName;
  link.click();
  URL.revokeObjectURL(url);
}

// Explicit file names: block or group, then the export date.
export function exportFileName(label: string, format: string): string {
  const safeLabel = label.trim().replace(/[^A-Za-z0-9]+/g, '-').replace(/^-|-$/g, '').toLowerCase();
  return `groupswitch_${safeLabel}_${new Date().toISOString().slice(0, 10)}.${format}`;
}
