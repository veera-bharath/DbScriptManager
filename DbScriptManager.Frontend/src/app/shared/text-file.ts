/** Copies text to the clipboard (needs HTTPS or localhost). */
export function copyText(text: string): Promise<void> {
  return navigator.clipboard.writeText(text);
}

/** Saves text as a file through the browser's download. */
export function downloadText(fileName: string, text: string, mimeType = 'application/sql'): void {
  const url = URL.createObjectURL(new Blob([text], { type: `${mimeType};charset=utf-8` }));
  const link = document.createElement('a');
  link.href = url;
  link.download = fileName;
  link.click();
  setTimeout(() => URL.revokeObjectURL(url), 1000);
}

export function lineCount(text: string): number {
  return text.length === 0 ? 0 : text.split('\n').length;
}
