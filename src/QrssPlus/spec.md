# Specification for Agents
* This website is QRSS Plus (Live radio spectrograms from QRSS grabbers around the world)
* index.html should display a collection of active QRSS Grabbers
* data for each grabber (grabber info, active state, and recent images) is sourced from a json file:
    * when developing locally, it's ./sample-data/index.json
    * when deployed, it's https://qrss-plus-bucket.s3.us-east-2.amazonaws.com/index.json
* additional information about the last time a grabber was live is sourced from another json file:
    * when developing locally, it's ./sample-data/last-active.json
    * when deployed, it's https://qrss-plus-bucket.s3.us-east-2.amazonaws.com/last-active.json
* The page should display only active grabbers using images. 
    * At the top of the page there should be a grid of thumbnails showing the latest grabs from all active grabbers. Each thumbnail should link to the grabber details area.
    * The grabber details area (one per grabber) should appear as a card that shows the grabber details, the full size latest grabber image, and a collection of thumbnails for historical grabs.
    * The card title should be the grabber ID.
    * The card subtitle should be formatted like "<name> (<callsign>) in <location> (website)"
    * The card subtitle link to https://www.qrz.com/lookup/<callsign> when displaying the callsign.
    * The card subtitle link to the website using the word "website".
* The bottom of the page should display a table of all grabbers and indicate when the last time each was updated. If a grabber hasn't updated in more than 7 days, mark it as yellow. If it hasn't been active in more than 30 days, mark it as red.
* Add a footer to include a copyright (with year and QRSS.org), "by Scott Harden (AJ4VD) and Andy (G0FTD)", and "view source on GitHub" with a link to https://github.com/swharden/qrss.org