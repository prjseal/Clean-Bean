import ApiDown from '@/components/ApiDown';
import { getDictionary } from '@/lib/umbraco';
import ContactForm from './ContactForm';

export const metadata = { title: 'Contact' };

export default async function ContactPage() {
  const { down, t } = await getDictionary();

  // The kit's dictionary has the sent message and the email placeholder. It
  // has no items for the field labels or the button, so those are fallbacks
  // until an editor adds the keys below.
  const labels = {
    name: t('Contact.Name', 'Your name'),
    email: t('Contact.Email', 'Email address'),
    emailPlaceholder: t('Forms.EmailPlaceholder', 'you@example.com'),
    message: t('Contact.Message', 'Message'),
    send: t('Contact.Send', 'Send message'),
    sending: t('Contact.Sending', 'Sending'),
    sent: t('Contact.Sent', "Thanks, your message is on its way. We'll reply to the email you gave us."),
    fixErrors: t('Contact.FixErrors', 'Check the form and try again.'),
  };

  return (
    <>
      <h1 data-testid="page-title">Contact</h1>
      <p className="lede">Send the café a message. It is stored and emailed by the Umbraco site.</p>
      {down && <ApiDown detail="The form will not send until it does." />}
      <ContactForm labels={labels} />
    </>
  );
}
