import { AbstractControl } from '@angular/forms';
import { minimumAge, passwordStrength } from './validators';

function control(value: unknown): AbstractControl {
  return { value } as AbstractControl;
}

describe('minimumAge', () => {
  const validate = minimumAge(18);

  function localDate(date: Date): string {
    const month = String(date.getMonth() + 1).padStart(2, '0');
    const day = String(date.getDate()).padStart(2, '0');

    return `${date.getFullYear()}-${month}-${day}`;
  }

  function yearsAgo(years: number, offsetDays = 0): string {
    const date = new Date();

    date.setFullYear(date.getFullYear() - years);
    date.setDate(date.getDate() + offsetDays);

    return localDate(date);
  }

  it('passes an empty value so required can own that message', () => {
    expect(validate(control(''))).toBeNull();
    expect(validate(control(null))).toBeNull();
  });

  it('accepts someone comfortably over the limit', () => {
    expect(validate(control(yearsAgo(30)))).toBeNull();
  });

  it('accepts someone who turned eighteen yesterday', () => {
    expect(validate(control(yearsAgo(18, -1)))).toBeNull();
  });

  it('accepts someone whose eighteenth birthday is today', () => {
    expect(validate(control(yearsAgo(18)))).toBeNull();
  });

  it('rejects someone who turns eighteen tomorrow', () => {
    expect(validate(control(yearsAgo(18, 1)))).toEqual({ minimumAge: { required: 18 } });
  });

  it('rejects a clearly underage date', () => {
    expect(validate(control(yearsAgo(10)))).toEqual({ minimumAge: { required: 18 } });
  });

  it('reports an unparseable date separately', () => {
    expect(validate(control('not-a-date'))).toEqual({ date: true });
  });

  it('rejects a date that does not exist on the calendar', () => {
    expect(validate(control('2009-02-30'))).toEqual({ date: true });
  });

  it('rejects a loosely formatted date rather than guessing at it', () => {
    expect(validate(control('2009-2-3'))).toEqual({ date: true });
  });
});

describe('passwordStrength', () => {
  it('scores an empty password zero', () => {
    expect(passwordStrength('')).toBe(0);
  });

  it('scores a short weak password low', () => {
    expect(passwordStrength('abc')).toBe(0);
  });

  it('rewards length, mixed case, digits and length or symbols', () => {
    expect(passwordStrength('Passw0rdLong!')).toBe(4);
  });

  it('never exceeds four', () => {
    expect(passwordStrength('A'.repeat(40) + 'a1!')).toBeLessThanOrEqual(4);
  });

  it('increases as a password gains character classes', () => {
    const scores = [
      passwordStrength('abcdefgh'),
      passwordStrength('abcdefgH'),
      passwordStrength('abcdefgH1'),
      passwordStrength('abcdefgH1!')
    ];

    expect(scores).toEqual([...scores].sort((a, b) => a - b));
  });
});
