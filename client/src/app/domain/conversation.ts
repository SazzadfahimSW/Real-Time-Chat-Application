export function conversationIdFor(a: string, b: string): string {
  const left = a.toLowerCase();
  const right = b.toLowerCase();

  return left <= right ? `${left}:${right}` : `${right}:${left}`;
}