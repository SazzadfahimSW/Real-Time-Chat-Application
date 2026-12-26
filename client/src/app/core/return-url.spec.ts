import { safeReturnUrl } from './return-url';

describe('safeReturnUrl', () => {
  it('keeps an in-app path', () => {
    expect(safeReturnUrl('/join/abc123')).toBe('/join/abc123');
  });

  it('keeps a path with a query string', () => {
    expect(safeReturnUrl('/chat?c=1')).toBe('/chat?c=1');
  });

  it('falls back when there is no value', () => {
    expect(safeReturnUrl(null)).toBe('/chat');
    expect(safeReturnUrl(undefined)).toBe('/chat');
    expect(safeReturnUrl('')).toBe('/chat');
  });

  it('refuses an absolute url to another site', () => {
    expect(safeReturnUrl('https://evil.example/steal')).toBe('/chat');
  });

  it('refuses a protocol relative url', () => {
    expect(safeReturnUrl('//evil.example/steal')).toBe('/chat');
  });

  it('refuses a backslash path that some browsers treat as a host', () => {
    expect(safeReturnUrl('/\\evil.example')).toBe('/chat');
  });

  it('refuses a bare path with no leading slash', () => {
    expect(safeReturnUrl('join/abc123')).toBe('/chat');
  });

  it('honours a caller supplied fallback', () => {
    expect(safeReturnUrl(null, '/sign-in')).toBe('/sign-in');
  });
});
