# Repository Guide

QRSS.org hosts resources for ultra-narrowband amateur radio. The main projects live under `src/`.

## Projects

- `src/Qrss.org/`: Static QRSS.org landing page (`index.html`).
- `src/QrssPlus/`: Static QRSS Plus frontend (`index.html`). It fetches `index.json` and `last-active.json` from the public S3 bucket and renders active grabbers, recent images, and the dashboard. `spec.md` describes the intended UI and data behavior; keep the frontend pointed at the remote JSON in local development too. When making frontend changes, update both `index.html` and `spec.md` to keep the implementation and specification in sync.
- `src/QrssPlusUpdater/`: .NET 10 class library that downloads grabber definitions and images, creates thumbnails, uploads each run to S3, and generates run indexes and activity metadata. `FullRun.Execute()` is the orchestration entry point.
- `src/QrssPlusUpdater.Lambda/`: AWS Lambda adapter that invokes `FullRun.Execute()`. `.github/workflows/deploy-updater.yml` deploys it to AWS on relevant pushes to `main` or manual dispatch.
- `src/QrssPlusUpdater.Tests/`: NUnit tests for updater behavior; sample grabber data is under `sample-data/`.
- `dev/oldsite/`: Archived copy of the former site; treat as historical content.

## Data flow and commands

The updater reads the current grabber list, fetches grabber images in parallel, uploads originals and 150×100 thumbnails under a timestamped `grabs/` folder, then writes run indexes and `last-active.json`. Old image folders are removed after eight hours. For every active grabber it also writes `stack10/{id}.jpg`, a full-resolution average of that grabber's 10 most recent unique images (fewer if fewer exist; only images matching the newest image's dimensions are used), overwritten on each run. The frontend consumes the generated JSON and image URLs from the bucket.

From the repository root:

```sh
dotnet build src/QrssPlus.slnx
dotnet test src/QrssPlus.slnx
```

Local S3 integration tests require AWS CLI v2 credentials (`aws login --profile default`). Lambda deployment uses GitHub Actions and its configured AWS role; do not deploy manually unless requested.
