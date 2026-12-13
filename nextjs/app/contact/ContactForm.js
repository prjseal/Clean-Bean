'use client';

import { useActionState } from 'react';
import { sendContactMessage } from './actions';

const initialState = { status: 'idle', values: {}, fieldErrors: {}, formErrors: [] };

function Field({ name, label, state, children }) {
  const errors = state.fieldErrors[name] ?? [];
  return (
    <div className="field">
      <label htmlFor={name}>{label}</label>
      {children({
        id: name,
        name,
        defaultValue: state.values[name] ?? '',
        'aria-invalid': errors.length > 0 || undefined,
        'aria-describedby': errors.length > 0 ? name + '-error' : undefined,
        'data-testid': 'contact-' + name,
      })}
      {errors.length > 0 && (
        <p className="field__error" id={name + '-error'} data-testid="contact-field-error" data-field={name}>
          {errors.join(' ')}
        </p>
      )}
    </div>
  );
}

export default function ContactForm({ labels }) {
  const [state, formAction, pending] = useActionState(sendContactMessage, initialState);

  if (state.status === 'success') {
    return (
      <p className="notice notice--success" role="status" data-testid="contact-success">
        {labels.sent}
      </p>
    );
  }

  const hasErrors = state.status !== 'idle';

  return (
    // noValidate leaves the checking to the API, so its own messages are shown.
    <form className="contact-form" action={formAction} noValidate data-testid="contact-form">
      {hasErrors && (
        <div
          className="notice notice--error"
          role="alert"
          data-testid={state.status === 'down' ? 'api-down' : 'contact-error'}
        >
          {state.formErrors.length > 0 ? (
            state.formErrors.map((error) => <p key={error}>{error}</p>)
          ) : (
            <p>{labels.fixErrors}</p>
          )}
        </div>
      )}

      <Field name="name" label={labels.name} state={state}>
        {(props) => <input type="text" autoComplete="name" {...props} />}
      </Field>
      <Field name="email" label={labels.email} state={state}>
        {(props) => <input type="email" autoComplete="email" placeholder={labels.emailPlaceholder} {...props} />}
      </Field>
      <Field name="message" label={labels.message} state={state}>
        {(props) => <textarea rows={6} {...props} />}
      </Field>

      <button type="submit" className="button" disabled={pending} data-testid="contact-submit">
        {pending ? labels.sending : labels.send}
      </button>
    </form>
  );
}
