export const EMAIL_PATTERN = String.raw`^[^@\s]+@[^@\s]+\.[^@\s]+$`;

const emailRx = new RegExp(EMAIL_PATTERN);

export function isEmail(value: string): boolean {
  const v = value.trim();
  return v.length <= 254 && emailRx.test(v);
}

export function isPersonName(value: string): boolean {
  const n = value.trim().length;
  return n >= 1 && n <= 80;
}
