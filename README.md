# QRSS.org

QRSS.org is a collection of resources for ultra-narrowband amateur radio experimentation. It includes **QRSS Plus**, a collection of live spectrograms from around the world to enable global monitoring QRSS frequencies in real time.

## Credential Setup for Local Testing

The S3 upload test uses temporary credentials from AWS CLI v2's `aws login` command. 

```sh
aws --version
aws login --profile default
aws sts get-caller-identity --profile default
```