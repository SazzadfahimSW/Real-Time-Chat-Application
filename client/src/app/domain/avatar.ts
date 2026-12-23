const PALETTE: readonly (readonly [string, string])[] = [
  ['#4a6fd8', '#2f4fa8'],
  ['#d8734a', '#a8482f'],
  ['#4ab88a', '#2f8a63'],
  ['#9a6fd8', '#6b48a8'],
  ['#d84a7f', '#a82f5c'],
  ['#d8a74a', '#a87c2f'],
  ['#4ab8b8', '#2f8a8a'],
  ['#8a9a4a', '#5c702f']
];

export function avatarBackground(name: string | null | undefined): string {
  const [from, to] = PALETTE[hash(name ?? '') % PALETTE.length];

  return `linear-gradient(135deg, ${from}, ${to})`;
}

export function initial(name: string | null | undefined): string {
  return (name?.trim().charAt(0) || '?').toUpperCase();
}

function hash(value: string): number {
  let result = 0;

  for (let index = 0; index < value.length; index++) {
    result = (result * 31 + value.charCodeAt(index)) >>> 0;
  }

  return result;
}