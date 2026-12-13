'use server';

import { postContactForm, umbracoUrl } from '@/lib/umbraco';

const FIELDS = ['name', 'email', 'message'];

/**
 * Posts the contact form to Umbraco from the Next.js server. The state it
 * returns is { status, values, fieldErrors, formErrors }, where status is
 * "idle", "success", "invalid", "limited" or "down".
 */
export async function sendContactMessage(previousState, formData) {
  const values = Object.fromEntries(FIELDS.map((field) => [field, String(formData.get(field) ?? '')]));
  const result = await postContactForm(values);

  if (result.ok) {
    return { status: 'success', values: {}, fieldErrors: {}, formErrors: [] };
  }

  if (result.down) {
    return {
      status: 'down',
      values,
      fieldErrors: {},
      formErrors: [`The Umbraco site is not answering at ${umbracoUrl()}. Your message was not sent.`],
    };
  }

  if (result.status === 429) {
    return {
      status: 'limited',
      values,
      fieldErrors: {},
      formErrors: ['Too many messages have been sent. Wait a minute, then try again.'],
    };
  }

  // A 400 is ASP.NET's ValidationProblemDetails: { errors: { Name: ["..."] } }.
  // The keys are the C# property names, so match them without regard to case.
  const fieldErrors = {};
  const formErrors = [];
  for (const [key, messages] of Object.entries(result.data?.errors ?? {})) {
    const field = FIELDS.find((name) => name === key.toLowerCase());
    const list = Array.isArray(messages) ? messages : [String(messages)];
    if (field) {
      fieldErrors[field] = [...(fieldErrors[field] ?? []), ...list];
    } else {
      formErrors.push(...list);
    }
  }
  if (Object.keys(fieldErrors).length === 0 && formErrors.length === 0) {
    formErrors.push(`The message was not accepted (the API answered ${result.status}).`);
  }

  return { status: 'invalid', values, fieldErrors, formErrors };
}
