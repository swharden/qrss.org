# Specification for Agents
* This website is QRSS Plus (Live radio spectrograms from QRSS grabbers around the world)
* The QRSS Plus updater retains grab image folders for 8 hours before deleting them from the bucket.
* index.html should display a collection of active QRSS Grabbers
* Use Bootstrap 5 for CSS styling
* Use a fluid layout that occupies the available page width.
* Use a light gray page background and white backgrounds for cards.
* data for each grabber (grabber info, active state, and recent images) is sourced from a json file:
    * retrieve it via HTTP from https://qrss-plus-bucket.s3.us-east-2.amazonaws.com/index.json on all hosts, including during local development; do not use local sample data.
    * the `UniqueGrabUrls` property for each grabber contains a collection of URLs for full size active grabber images.
    * full images may be arbitrary dimensions and use different file formats (.jpg and .png are typical)
    * derive thumbnail URLs from the full image URLs by replacing `/images/` with `/thumbnails/` and replacing the filename extension with `.jpg` (append `.jpg` if there is no extension).
    * thumbnails are sized 150x100px and their URLs always use a `.jpg` extension, regardless of the full image format.
* additional information about the last time a grabber was live is sourced from another json file:
    * retrieve it via HTTP from https://qrss-plus-bucket.s3.us-east-2.amazonaws.com/last-active.json on all hosts, including during local development.
* Active Grabbers Thumbnails
    * At the top of the page there should be a grid of thumbnails showing the latest grabs from all active grabbers. 
    * Include a grabber in the active thumbnail list only when its `IsActive` property is true and it is enabled; image URLs alone do not make it active.
    * Each thumbnail should link to the grabber details area. 
    * Thumbnails should be 150x100 px. 
    * Use explicit sizing for all thumbnails to prevent the page from shifting as the images are loaded or if loading of some images fails.
    * Give each thumbnail link a fixed 150x100px container with clipped overflow so broken-image alt text cannot change the grid layout.
    * Show each grabber ID in a small label at the top of its thumbnail. The shaded label background should fit the text, up to the thumbnail width, and truncate longer IDs.
    * Use square corners, a dark border, and a box shadow of `0 3px 5px rgba(0, 0, 0, .5)` on thumbnail containers.
    * Keep .75rem of space between thumbnails.
    * Use a heading label similar to "Active Grabbers (63 of 172)"
* Active Grabber Detail Cards
    * The grabber details area (one per grabber) should appear as a card that shows the grabber details, the full size latest grabber image, and a collection of thumbnails for historical grabs, including the latest grab.
    * Only show detail cards for grabbers included in the active list: their `IsActive` property must be true and they must be enabled.
    * The card heading should be formatted as "<callsign> - <title>" and link to its own card using the grabber ID as the anchor.
    * Give detail cards a subtle box shadow to visually lift them from the page.
    * Keep the linked card heading dark even when its self-link is visited.
    * The card subtitle should be formatted like "<name> (<callsign>) in <location> (website)"
    * The card subtitle link to https://www.qrz.com/lookup/<callsign> when displaying the callsign.
    * The card subtitle link to the website using the word "website".
    * Display the latest full-size image without a maximum-height constraint; limit its width to the card. Give it a dark outline and a `0 3px 5px rgba(0, 0, 0, .5)` shadow.
    * Above the latest image (not overlaid on it), show a centered "Latest grab" heading with a muted subtitle like "The most recent unique grab, updated at 19:52 UTC (12 min ago)", using the latest grab's UTC timestamp and age in minutes. If the timestamp is unknown, the subtitle is just "The most recent unique grab".
    * Overlay an inset label on each historical thumbnail with its UTC timestamp and age in minutes, formatted like "19:52 (123 min)".
    * Wrap historical thumbnails onto additional rows as needed instead of requiring horizontal scrolling.
    * Below historical grabs, show a centered "Long Grab" strip when long view is enabled and history is available, with extra space above its heading. Use the same time-filtered historical grabs, including the latest grab, in the same order and count, and show each as a 25×500 image in one horizontal row. Derive each skinny image URL by deriving its thumbnail URL and replacing `/thumbnails/` with `/skinny/`; these skinny images form one continuous long grab when placed side by side. Give the strip a dark outline and a `0 3px 5px rgba(0, 0, 0, .5)` shadow. Below the "Long Grab" heading, show a muted subtitle like "The last 48 grabs stitched together", where the number is how many grabs are in the strip.
    * Below the Long Grab strip (or below historical grabs when the strip is hidden), show a centered "Stack" section when the Stack switch is on. It shows the image at `stack10/<grabber ID>.jpg` in the bucket, which is a full-resolution average of the grabber's 10 most recent unique grabs and is overwritten on every updater run. Add a cache-busting query parameter based on `index.json`'s `Updated` value so each refresh loads the newest stack. Below the heading, show a muted subtitle like "Average of the last 10 unique grabs", using the smaller of 10 and the grabber's unique grab count. Style it like the latest image. Clicking it opens the stack in the fullscreen viewer. If the stack image fails to load, remove the Stack section.
    * Provide a selector near the header switches with "no history", "2hr history", and "8hr history" options; default to 8hr history and update the visible history immediately when the selection changes. The no history option hides the historical grabs section entirely. Remember the selected history range across page reloads.
    * Add a "Long grab" switch beneath Auto-refresh. It is hidden in mobile view, enabled by default on desktop, and its setting persists across reloads and data refreshes. Turning it off hides the Long Grab strip. Changing the history range updates both historical thumbnails and the Long Grab strip to the same filtered set; no history hides both sections.
    * Add a "Stack" switch beneath Long grab. It is on by default, its setting persists across reloads and data refreshes, and turning it off hides the Stack section. In mobile view the switch is hidden and disabled, and stacks are never shown.
    * Clicking the latest image or a historical thumbnail opens the full-size image in an in-page fullscreen viewer, not a new window.
    * The fullscreen viewer has a close button and can also be dismissed by clicking its backdrop or pressing Escape.
* Submit a Grabber:
    * Add a "Submit a Grabber" button beside the Grabber Dashboard button.
    * Keep the grabber submission instructions hidden by default near the top of the page; pressing the button makes them visible.
    * To submit or modify a grabber listing, E-mail Andy (G0FTD) punkbiscuit@googlemail.com or post a message to the [Knights QRSS Mailing List](https://groups.io/g/qrssknights) and provide the latest grabber information:
        * Callsign
        * Location
        * URL to the grabber image
        * URL to a personal website (optional)
    * Dropbox users must ensure their URL returns an _image file_, not a _web page_ that displays an image. To fix this, replace `www.dropbox.com` with `dl.dropboxusercontent.com` in the URL.
    * If the URL contains a `?`, delete it and all the characters after it.
* Near the top of the desktop page, show buttons labeled "Geophysical Alert", "Aurora Forecast", "Global foF2 Map", "Sunlit Map", "Grabber Dashboard", and "Submit a Grabber".
    * Each button toggles its matching card beneath the buttons. Only one card may be visible at a time; pressing the selected button again hides its card.
    * The Geophysical Alert card fetches https://services.swpc.noaa.gov/text/wwv.txt when opened, shows a spinner while loading, and omits lines beginning with `:` or `#`.
    * The Aurora Forecast card displays the Northern and Southern Hemisphere forecast images side by side from https://services.swpc.noaa.gov/images/aurora-forecast-northern-hemisphere.jpg and https://services.swpc.noaa.gov/images/aurora-forecast-southern-hemisphere.jpg.
    * The Global foF2 Map card displays https://www.sws.bom.gov.au/Images/HF%20Systems/Global%20HF/Ionospheric%20Map/West/fof2_maps.png responsively within the card.
    * The Sunlit Map card displays https://www.hamqsl.com/solarmuf.php at up to 600px wide, shrinking to fit its container.
    * The Grabber Dashboard card contains the dashboard table and an "Add New Grabber" button.
    * The Submit a Grabber card contains the grabber submission instructions.
* The Grabber Dashboard card appears above Active Grabbers and contains a table listing all grabbers, including disabled grabbers, with ID, Callsign, Title, Name, Location, Image URL, Website, Enabled, Last updated, and Edit columns.
    * Image URL and Website cells use short link labels instead of displaying full URLs.
    * Give the table a single outline around its outside edge, without borders between columns.
    * Each row's edit button and the "Add New Grabber" button open the same modal. It contains Callsign, Title, ID, Name, Location, Website URL, Image URL, and Enabled fields.
    * The ID guidance says to use the callsign for one grabber or callsign-band when a callsign has multiple grabbers; IDs must be unique and contain no spaces or other special characters.
    * Editing and adding are not implemented. Show an info-style warning, keep Save and Delete disabled, and allow the modal to be closed with Cancel.
    * Match the table heading background to the primary button face and use light text; retain mouseover effects without striped row coloring.
    * Apply row colors in this order: disabled grabbers are gray; enabled grabbers with no update time or no activity for more than 30 days are red; other enabled grabbers that have not updated in more than 7 days are yellow.
* Header:
    * Title: QRSS Plus
    * Subtitle: Automatically Updating Active QRSS Grabbers List
    * Sub-Subtitle: "by Scott Harden (AJ4VD) and Andy (G0FTD)"
    * Include a "What is QRSS?" link to https://swharden.com/blog/2020-10-03-new-age-of-qrss/
    * Include links to [QRSS Frequencies](https://swharden.com/blog/2020-10-03-new-age-of-qrss/#qrss-frequency-bands)
    * Include a "last updated" message that shows the timestamp and the age formatted similar to "x minutes ago"
    * Include a realtime clock that shows the UTC time for comparison.
    * Include a note that the grabbers are updated every 10 minutes on the 2s (:02, :12, :22, etc.)
* Footer: 
    * copyright (with year and QRSS.org)
    * "by Scott Harden (AJ4VD) and Andy (G0FTD)"
    * "view source on GitHub" with a link to https://github.com/swharden/qrss.org
    * Show the build date and the deployed commit's short git hash beside the GitHub link. The deployment workflow fills these values into the generated HTML at build time; the source HTML contains placeholders only.
    * Keep the GitHub link, build date, and deployed commit hash visible in mobile view.
* Callsign links:
    * "Scott Harden (AJ4VD)" in the header and footer should link to https://swharden.com
    * "Andy (G0FTD)" in the header and footer should link to https://sites.google.com/view/andy-g0ftd
* Mobile view: 
    * add an optional query parameter `?view=mobile` when enables a mobile view where it only shows a minimal header and a grid of thumbnails for active grabbers. 
    * When a thumbnail is clicked, show the full size image in the in-page fullscreen viewer.
    * Enable mobile view by default when a mobile device is detected or the viewport is narrower than 600px, unless the user has provided a view preference.
    * Add a checkbox to toggle mobile view, rewriting the URL to reflect the selection and remembering the user's preference. `?view=mobile` explicitly enables mobile view; `?view=desktop` explicitly disables it. The URL parameter takes precedence over the saved preference.
    * Stack the Mobile view and Auto-refresh switches vertically.
    * Keep the header vertically compact by reducing excess page padding, header margins, and gaps between header elements.
    * Group the data last updated, current UTC, and grabber update schedule lines in a visually distinct header callout with a transparent background and a thick, styled left accent border.
    * Use the status callout's blue accent color for buttons, with darker hover and active states, and keep the callout's vertical padding compact.
    * Place a link to https://qrss.org before the "What is QRSS?" link in the header.
    * Hide the thumbnail history range selector in mobile view.
* Auto-refresh:
    * Add a switch near Mobile view, disabled by default for new visitors and remember its selected state across page reloads.
    * When enabled, fetch `index.json` and `last-active.json` every minute. Regenerate the page only when the fetched `index.json` object's `Updated` property differs from its value on the previous successful fetch.
    * When disabled, stop periodic refreshes; re-enabling triggers a refresh and resumes the one-minute interval.
* Submit a Grabber instructions should be visually isolated in a white card.

## Ongoing change tracking

Update this specification whenever a requested QRSS Plus behavior or UI change is implemented, so it remains the reference for current and future requested behavior.
