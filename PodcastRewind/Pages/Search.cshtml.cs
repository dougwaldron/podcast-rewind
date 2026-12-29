using iTunesPodcastFinder;
using iTunesPodcastFinder.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace PodcastRewind.Pages;

public class SearchModel : PageModel
{
    // https://podcasters.apple.com/support/904-availability-of-apple-podcasts-features
    private const string CountryCodes =
        "AE AF AG AI AL AM AO AR AT AU AZ BA BB BE BF BG BH BJ BM BN BO BR BS BT BW BY BZ CA CD CG CH CI CL " +
        "CM CN CO CR CV CY CZ DE DK DM DO DZ EC EE EG ES FI FJ FM FR GA GB GD GE GH GM GR GT GW GY HK HN HR " +
        "HU ID IE IL IN IQ IS IT JM JO JP KE KG KH KN KR KW KY KZ LA LB LC LK LR LT LU LV LY MA MD ME MG MK " +
        "ML MM MN MO MR MS MT MU MV MW MX MY MZ NA NE NG NI NL NO NP NR NZ OM PA PE PG PH PK PL PT PW PY QA " +
        "RO RS RU RW SA SB SC SE SG SI SK SL SN SR ST SV SZ TC TD TH TJ TM TN TO TR TT TW TZ UA UG US UY UZ " +
        "VC VE VG VN VU XK YE ZA ZM ZW";

    public static IReadOnlyList<SelectListItem> Countries { get; } = CountryCodes.Split(' ')
        .Select(code => new SelectListItem(GetCountryName(code), code))
        .OrderBy(country => country.Text, StringComparer.InvariantCulture)
        .ToArray();

    [BindProperty(SupportsGet = true)]
    [Display(Name = "Search for:")]
    public string? Search { get; set; }

    [BindProperty(SupportsGet = true)]
    [Display(Name = "Country or region:")]
    public string? Country { get; set; }

    public List<Podcast> SearchResults { get; private set; } = [];
    public bool ShowSearchResults { get; private set; }

    [BindProperty]
    [Display(Name = "Feed URL:")]
    public string? FeedUrl { get; set; }

    private readonly PodcastFinder _finder = new();

    private static string GetCountryName(string code)
    {
        try
        {
            return new RegionInfo(code).EnglishName;
        }
        catch (ArgumentException)
        {
            // The host may not have region data for every Apple storefront.
            return code;
        }
    }

    public async Task<IActionResult> OnGetAsync()
    {
        if (!Countries.Any(item => item.Value.Equals(Country, StringComparison.OrdinalIgnoreCase)))
        {
            Country = "US";
            ModelState.Remove(nameof(Country));
        }

        if (string.IsNullOrWhiteSpace(Search)) return Page();

        try
        {
            // PodcastFinder inserts the term directly into the query string.
            SearchResults = (await _finder.SearchPodcastsAsync(Uri.EscapeDataString(Search), 30, country: Country))
                .Where(podcast => podcast.FeedUrl is not null).ToList();
            ShowSearchResults = true;
        }
        catch (HttpRequestException)
        {
            ModelState.AddModelError(string.Empty,
                "The iTunes podcast search service did not respond.");
        }

        return Page();
    }
}
