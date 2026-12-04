namespace Higgs.Blazor.Foundation.Authentication.Token
{
    public class TokenDTO
    {
        public string Token { get; set; }

        public string RefreshToken { get; set; }
    }


    public class TokenRequestDTO
    {
        public string? Email { get; set; }
        public long? PhoneNumber { get; set; }
        public string Password { get; set; } = default!;
    }
}
