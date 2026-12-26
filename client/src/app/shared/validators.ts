import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';

const ISO_DATE = /^(\d{4})-(\d{2})-(\d{2})$/;

export function minimumAge(years: number): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const value = control.value;

    if (!value) return null;

    const parts = ISO_DATE.exec(String(value));

    if (!parts) return { date: true };

    const year = Number(parts[1]);
    const month = Number(parts[2]);
    const day = Number(parts[3]);

    const birth = new Date(year, month - 1, day);

    const real =
      birth.getFullYear() === year &&
      birth.getMonth() === month - 1 &&
      birth.getDate() === day;

    if (!real) return { date: true };

    const now = new Date();
    const today = new Date(now.getFullYear(), now.getMonth(), now.getDate());
    const cutoff = new Date(year + years, month - 1, day);

    return cutoff <= today ? null : { minimumAge: { required: years } };
  };
}

export function passwordStrength(password: string): number {
  if (!password) return 0;

  let score = 0;

  if (password.length >= 8) score++;
  if (/[a-z]/.test(password) && /[A-Z]/.test(password)) score++;
  if (/\d/.test(password)) score++;
  if (password.length >= 12 || /[^A-Za-z0-9]/.test(password)) score++;

  return score;
}
