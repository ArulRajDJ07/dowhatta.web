namespace DoWhatta.Web.Platform.Tests.Other;

// Same short name as DoWhatta.Web.Platform.Tests.ICountryLookup, to test ambiguity.
public interface ICountryLookup
{
    List<Country> GetCountries();
}
