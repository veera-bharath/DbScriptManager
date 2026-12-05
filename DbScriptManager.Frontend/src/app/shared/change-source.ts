import { ChangeSource } from '../core/api/api-types';

const labels: Record<ChangeSource, string> = {
  Ui: 'Web app',
  Api: 'API',
  Mcp: 'AI assistant',
  System: 'System'
};

/** How a change source is shown to people: "Mcp" becomes "AI assistant". */
export function changeSourceLabel(source: ChangeSource): string {
  return labels[source];
}

export const changeSources = Object.keys(labels) as ChangeSource[];
