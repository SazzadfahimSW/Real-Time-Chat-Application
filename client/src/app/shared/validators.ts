import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';

export function minimumAge(years: number): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const value = control.value;

    if (!value) return null;

    const birth = new Date(value);

    if (Number.isNaN(birth.getTime())) return { date: true };

    const now = new Date();

    const cutoff = new Date(
      birth.getFullYear() + years, birth.getMonth(), birth.getDate());

    return cutoff <= now ? null : { minimumAge: { required: years } };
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