// The Leaflet visit map, split out of script.js so Leaflet's weight (the
// bulk of the old script.js bundle) never loads with the page at all —
// script.js injects <script src="map.js"> only once #visit-map is about to
// scroll into view. By the time this file runs the map element is known to
// exist and be near the viewport, so it initialises immediately (still
// guarded, in case it's ever included directly).
import L from 'leaflet';

(() => {
  const mapEl = document.getElementById('visit-map');
  if (!mapEl) return;

  const cafeLatLng = [51.5056, -0.0908];

  const visitMap = L.map(mapEl, {
    center: cafeLatLng,
    zoom: 16,
    scrollWheelZoom: false,
    keyboard: false,
  });
  visitMap.attributionControl.setPrefix(false);

  L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
    attribution: '&copy; <a href="https://www.openstreetmap.org/copyright" target="_blank" rel="noopener">OpenStreetMap</a> contributors',
    maxZoom: 19,
  }).addTo(visitMap);

  const pinIcon = L.divIcon({
    className: 'visit__map-pin',
    html: `
      <svg viewBox="-8 -8 216 136" width="46" height="29" aria-hidden="true">
        <rect x="0" y="0" width="150" height="26" rx="3" fill="var(--ink)"/>
        <rect x="8" y="30" width="134" height="26" rx="3" fill="var(--ink)"/>
        <rect x="16" y="60" width="118" height="26" rx="3" fill="var(--accent)"/>
        <rect x="24" y="90" width="102" height="30" rx="3" fill="var(--ink)"/>
        <path d="M150 46 C 195 46, 195 90, 150 90" stroke="var(--ink)" stroke-width="10" fill="none" stroke-linecap="round"/>
      </svg>
    `,
    iconSize: [46, 29],
    iconAnchor: [23, 29],
    popupAnchor: [0, -29],
  });

  const pinPopup = `
    <p class="visit__map-popup__name">Clean Bean</p>
    <p class="visit__map-popup__address">8 Stoney Street, Borough Market</p>
    <dl class="visit__map-popup__hours">
      <div><dt>Mon to Fri</dt><dd>7am til 4pm</dd></div>
      <div><dt>Sat</dt><dd>8am til 5pm</dd></div>
      <div><dt>Sun</dt><dd>8am til 2pm</dd></div>
    </dl>
  `;

  L.marker(cafeLatLng, { icon: pinIcon, keyboard: false })
    .addTo(visitMap)
    .bindPopup(pinPopup);

  // #visit-map is aria-hidden (the address/hours text above it, plus the
  // "View larger map" link outside it, are the accessible version of this
  // content), so nothing Leaflet renders inside it should be reachable by
  // keyboard Tab — mouse clicks on the zoom buttons/popup still work fine,
  // tabindex="-1" only pulls them out of sequential keyboard navigation.
  // The zoom/attribution controls exist as soon as the map does, but the
  // popup's close button is created lazily on open, so it needs its own pass.
  const detabify = (root) => {
    root.querySelectorAll('a[href], button, [tabindex]').forEach((el) => {
      el.setAttribute('tabindex', '-1');
    });
  };
  detabify(mapEl);
  visitMap.on('popupopen', (event) => detabify(event.popup.getElement()));
})();
