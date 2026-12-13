import { umbracoUrl } from '@/lib/umbraco';

/** Shown by every page when the Umbraco site cannot be reached. */
export default function ApiDown({ detail }) {
  return (
    <div className="notice notice--error" role="alert" data-testid="api-down">
      <p>
        <strong>{`The Umbraco site is not answering at ${umbracoUrl()}.`}</strong>
      </p>
      <p>
        {detail ? detail + ' ' : ''}Start the Clean Bean site, or set <code>UMBRACO_URL</code> to where it
        runs, then reload this page.
      </p>
    </div>
  );
}
