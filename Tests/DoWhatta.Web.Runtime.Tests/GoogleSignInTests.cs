using System.Text.Json;
using DoWhatta.Web.Platform.Service.Runtime;
using Xunit;

namespace DoWhatta.Web.Runtime.Tests
{
    public class GoogleSignInTests
    {
        private static JsonElement J(string json) => JsonDocument.Parse(json).RootElement.Clone();

        [Fact] public void On_with_a_client_id_gives_the_id() =>
            Assert.Equal("abc", GoogleSignIn.ReadClientId(J("""{"enabled":true,"clientId":"abc"}""")));

        [Theory]
        [InlineData("""{"enabled":false,"clientId":null}""")]
        [InlineData("""{"enabled":true,"clientId":""}""")]
        [InlineData("""{"enabled":true}""")]
        [InlineData("""[]""")]
        public void Off_or_malformed_hides_the_button(string json) => Assert.Null(GoogleSignIn.ReadClientId(J(json)));
    }
}
