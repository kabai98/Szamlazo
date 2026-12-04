import { TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { AccountSettingsComponent } from './account-settings.component';

describe('Original file retention preference', () => {
  async function render(keepOriginalFiles: boolean) {
    const fixture = TestBed.createComponent(AccountSettingsComponent);
    fixture.componentRef.setInput('settings', { defaultCategory: 'Egyéb', startPage: 'overview', keepOriginalFiles });
    fixture.componentRef.setInput('categories', ['Egyéb']);
    fixture.componentRef.setInput('email', 'settings@example.test');
    await fixture.whenStable();
    return fixture;
  }

  it('starts unchecked and only submits retention after an explicit save', async () => {
    const fixture = await render(false);
    const saved = vi.fn();
    fixture.componentInstance.saved.subscribe(saved);
    const checkbox: HTMLInputElement = fixture.nativeElement.querySelector('input[type="checkbox"]');
    expect(checkbox.checked).toBe(false);
    checkbox.click();
    await fixture.whenStable();
    expect(saved).not.toHaveBeenCalled();
    fixture.nativeElement.querySelector('form').dispatchEvent(new Event('submit', { bubbles: true, cancelable: true }));
    await fixture.whenStable();
    expect(saved).toHaveBeenCalledWith({ defaultCategory: 'Egyéb', startPage: 'overview', keepOriginalFiles: true });
  });

  it('resets retention to off without automatically saving', async () => {
    const fixture = await render(true);
    const saved = vi.fn();
    fixture.componentInstance.saved.subscribe(saved);
    const reset: HTMLButtonElement = fixture.nativeElement.querySelector('.settings-actions button[type="button"]');
    reset.click();
    await fixture.whenStable();
    expect(fixture.nativeElement.querySelector('input[type="checkbox"]').checked).toBe(false);
    expect(saved).not.toHaveBeenCalled();
  });
});
