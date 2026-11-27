using Amazon;
using Amazon.Runtime;
using Amazon.Runtime.CredentialManagement;
using Amazon.S3;

namespace QrssPlusUpdater;

public sealed record S3BucketCredentials(
    string BucketName = "qrss-plus-bucket",
    string Region = "us-east-2",
    string ProfileName = "default")
{
    public AmazonS3Client CreateClient()
    {
        CredentialProfileStoreChain profileChain = new();
        if (!profileChain.TryGetAWSCredentials(ProfileName, out AWSCredentials awsCredentials))
        {
            throw new InvalidOperationException(
                $"AWS profile '{ProfileName}' was not found or could not provide credentials. " +
                $"Run 'aws login --profile {ProfileName}' and ensure the profile is configured.");
        }

        return new AmazonS3Client(awsCredentials, RegionEndpoint.GetBySystemName(Region));
    }

    public static S3BucketCredentials Default => new();
}
