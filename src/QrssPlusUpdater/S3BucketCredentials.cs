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
        RegionEndpoint regionEndpoint = RegionEndpoint.GetBySystemName(Region);

        // Lambda supplies temporary credentials through its execution role. Let the
        // SDK resolve those credentials instead of looking for a local profile file.
        if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("AWS_LAMBDA_FUNCTION_NAME")))
            return new AmazonS3Client(regionEndpoint);

        CredentialProfileStoreChain profileChain = new();
        if (profileChain.TryGetAWSCredentials(ProfileName, out AWSCredentials awsCredentials))
            return new AmazonS3Client(awsCredentials, regionEndpoint);

        // Also allow the SDK's default chain for local environment credentials and
        // non-Lambda AWS compute roles.
        return new AmazonS3Client(regionEndpoint);
    }

    public static S3BucketCredentials Default => new();
}
