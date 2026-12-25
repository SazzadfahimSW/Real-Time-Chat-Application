import { Component, computed, forwardRef, input, signal } from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';

const MONTHS = [
  'January', 'February', 'March', 'April', 'May', 'June',
  'July', 'August', 'September', 'October', 'November', 'December'
];

@Component({
  selector: 'app-date-of-birth',
  templateUrl: './date-of-birth.html',
  providers: [
    {
      provide: NG_VALUE_ACCESSOR,
      useExisting: forwardRef(() => DateOfBirth),
      multi: true
    }
  ]
})
export class DateOfBirth implements ControlValueAccessor {
  readonly invalid = input(false);

  protected readonly months = MONTHS;

  protected readonly day = signal('');
  protected readonly month = signal('');
  protected readonly year = signal('');
  protected readonly disabled = signal(false);

  protected readonly years = computed(() => {
    const current = new Date().getFullYear();

    return Array.from({ length: 101 }, (_, index) => current - index);
  });

  protected readonly days = computed(() => {
    const month = Number(this.month());
    const year = Number(this.year());

    const count = month && year
      ? new Date(year, month, 0).getDate()
      : 31;

    return Array.from({ length: count }, (_, index) => index + 1);
  });

  private onChange: (value: string) => void = () => undefined;
  private onTouched: () => void = () => undefined;

  writeValue(value: string | null): void {
    if (!value) {
      this.day.set('');
      this.month.set('');
      this.year.set('');
      return;
    }

    const [year, month, day] = value.split('-');

    this.year.set(year ?? '');
    this.month.set(month ? String(Number(month)) : '');
    this.day.set(day ? String(Number(day)) : '');
  }

  registerOnChange(fn: (value: string) => void): void {
    this.onChange = fn;
  }

  registerOnTouched(fn: () => void): void {
    this.onTouched = fn;
  }

  setDisabledState(isDisabled: boolean): void {
    this.disabled.set(isDisabled);
  }

  protected setPart(part: 'day' | 'month' | 'year', event: Event): void {
    const value = (event.target as HTMLSelectElement).value;

    if (part === 'day') this.day.set(value);
    if (part === 'month') this.month.set(value);
    if (part === 'year') this.year.set(value);

    const maximum = this.days().length;

    if (Number(this.day()) > maximum) this.day.set(String(maximum));

    this.emit();
    this.onTouched();
  }

  private emit(): void {
    const day = Number(this.day());
    const month = Number(this.month());
    const year = Number(this.year());

    if (!day || !month || !year) {
      this.onChange('');
      return;
    }

    this.onChange(
      `${year}-${String(month).padStart(2, '0')}-${String(day).padStart(2, '0')}`);
  }
}