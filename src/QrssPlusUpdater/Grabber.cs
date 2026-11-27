namespace QrssPlusUpdater;

public class Grabber
{
    public required string ID { get; set; }
    public required string Callsign { get; set; }
    public required string Title { get; set; }
    public required string Name { get; set; }
    public required string Location { get; set; }
    public required string WebsiteUrl { get; set; }
    public required string ImageUrl { get; set; }
    public required bool Enabled { get; set; }

    /// <summary>
    /// Returns an error if there is one
    /// </summary>
    public string? Validate()
    {
        if (ID.Contains('-')) // TODO: IsAlphaNumeric()
            return "grabber ID must only contain alphanumeric characters";

        if (Callsign.Length < 3 || Callsign.Length > 10)
            return "invalid callsign length";

        if (!IsValidUrl(WebsiteUrl))
            return "invalid website URL";

        if (!IsValidUrl(ImageUrl))
            return "invalid image URL";

        string imageFilename = Path.GetFileName(ImageUrl);
        string imageExtension = Path.GetExtension(imageFilename);
        bool isValidExtension = imageExtension.ToLowerInvariant() switch
        {
            ".png" => true,
            ".jpg" => true,
            ".gif" => true,
            _ => false,
        };

        if (!isValidExtension)
            return $"invalid image URL file extension ({imageExtension})";

        return null;
    }

    public static bool IsValidUrl(string url)
    {
        return Uri.TryCreate(url, UriKind.Absolute, out Uri? result)
            && (result.Scheme == Uri.UriSchemeHttp || result.Scheme == Uri.UriSchemeHttps);
    }

    public static Grabber? FromCsvLine(string csvLine)
    {
        csvLine = csvLine.Trim();

        bool enabled = true;

        if (csvLine.StartsWith('#'))
        {
            enabled = false;
            csvLine = csvLine[1..];
        }

        // #ID,callsign,title,name,location,website,file
        // 0   1        2     3    4        5       6

        List<string> parts = CSV.SplitCsvLine(csvLine).Select(x => x.Trim()).ToList();
        if (parts.Count != 7)
            return null;

        if (parts[0] == "ID")
            return null;

        // TODO: more line validation?
        Grabber grabber = new()
        {
            ID = parts[0].ToLower(),
            Callsign = parts[1],
            Title = parts[2],
            Name = parts[3],
            Location = parts[4],
            WebsiteUrl = parts[5],
            ImageUrl = parts[6],
            Enabled = enabled,
        };

        string? error = grabber.Validate();
        if (error is not null)
            throw new InvalidDataException(error);

        return grabber;
    }

    public async Task<Grab> Download(HttpClient httpClient) => await Grab.Download(this, httpClient);
}
