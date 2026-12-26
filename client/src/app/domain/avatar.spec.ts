import { avatarBackground, initial } from './avatar';

describe('initial', () => {
  it('uppercases the first character', () => {
    expect(initial('sazzad')).toBe('S');
  });

  it('skips leading whitespace', () => {
    expect(initial('  rabiul')).toBe('R');
  });

  it('falls back to ? for empty, blank and missing names', () => {
    expect(initial('')).toBe('?');
    expect(initial('   ')).toBe('?');
    expect(initial(null)).toBe('?');
    expect(initial(undefined)).toBe('?');
  });
});

describe('avatarBackground', () => {
  it('returns a gradient', () => {
    expect(avatarBackground('sazzad')).toMatch(/^linear-gradient\(135deg, #[0-9a-f]{6}, #[0-9a-f]{6}\)$/);
  });

  it('is stable for the same name', () => {
    expect(avatarBackground('sazzad')).toBe(avatarBackground('sazzad'));
  });

  it('handles a missing name without throwing', () => {
    expect(avatarBackground(null)).toMatch(/^linear-gradient/);
  });

  it('spreads names across more than one colour', () => {
    const names = ['a', 'b', 'c', 'd', 'e', 'f', 'g', 'h', 'i', 'j'];
    const distinct = new Set(names.map(avatarBackground));

    expect(distinct.size).toBeGreaterThan(1);
  });
});
