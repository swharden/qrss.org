# QRSS.org

QRSS.org is a collection of resources for ultra-narrowband amateur radio experimentation. It includes **QRSS Plus**, a collection of live spectrograms from around the world to enable global monitoring QRSS frequencies in real time.

## Deployment

The QRSS Plus updater Lambda deploys automatically through GitHub Actions when changes are pushed to `main` that affect `src/QrssPlusUpdater.Lambda/`, `src/QrssPlusUpdater/`, or `.github/workflows/deploy-updater.yml`. The workflow can also be started manually from the Actions tab with `workflow_dispatch`.

## Local Frontend Testing

Serve the QRSS Plus frontend locally from the repository root:

```sh
python -m http.server 8000 --directory src/QrssPlus
```

Then open <http://localhost:8000>. The page fetches `index.json` and `last-active.json` from the public S3 bucket in local development, so local testing uses the current public data.

The grabber database is retrieved from the [QRSSplus grabbers.csv file](https://github.com/swharden/QRSSplus/blob/master/grabbers.csv).

## Local Backend Testing

The S3 upload integration test uses temporary credentials from AWS CLI v2's `aws login` command:

```sh
aws --version
aws login --profile default
aws sts get-caller-identity --profile default
```

Build and run the backend test suite from the repository root:

```sh
dotnet build src/QrssPlus.slnx
dotnet test src/QrssPlus.slnx
```
