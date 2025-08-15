using System.Text.RegularExpressions;
using System.Xml;
using System.ServiceModel.Syndication;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapGet("/api/last-rating", async (string username) =>
{
   
    var rssUrl = $"https://letterboxd.com/{username}/rss/";

    using var http = new HttpClient();
    var xml = await http.GetStringAsync(rssUrl);

    using var stringReader = new StringReader(xml);
    using var reader = XmlReader.Create(stringReader);
    var feed = SyndicationFeed.Load(reader);

    if (feed == null || !feed.Items.Any())
        return Results.NotFound(new { error = "Feed boş veya bulunamadı" });

   
    var item = feed.Items
        .OrderByDescending(i => i.PublishDate) // en yeni
        .FirstOrDefault(i =>
            (i.Summary?.Text?.Contains("★") ?? false) ||
            (i.Title?.Text?.Contains("★") ?? false));

    if (item == null)
        return Results.NotFound(new { error = "Son oylama bulunamadı (RSS içinde yıldız yok)." });

    
    var titleText = item.Title?.Text ?? "Bilinmiyor";
    
    var summary = item.Summary?.Text ?? "";

    
    var starMatch = Regex.Match(summary + " " + titleText, @"★{1,5}(?:½)?");

    double rating = 0.0;
    if (starMatch.Success)
    {
        var stars = starMatch.Value; 
        int full = stars.Count(c => c == '★');
        bool half = stars.Contains('½');
        rating = full + (half ? 0.5 : 0.0);
    }

    // Film linkini (ilk link) döndürmeye çalış
    var link = item.Links?.FirstOrDefault()?.Uri?.ToString() ?? feed.Links.FirstOrDefault()?.Uri?.ToString() ?? "";

    return Results.Ok(new
    {
        film = titleText,
        rating,
        publishedAt = item.PublishDate.UtcDateTime,
        link
    });
});

app.Run();
