using Higgs.Blazor.Foundation.Authentication.Token;
using Polly.Retry;

namespace Higgs.Blazor.Foundation.Http.policies;

public interface IApiRetryPolicy
{
    public AsyncRetryPolicy<HttpResponseMessage> GetRetryPolicyWithTokenRefresh(
        Func<Task> refreshTokenMethod);
    public AsyncRetryPolicy<HttpResponseMessage> GetWaitAnRetryPolicy(
        Func<Task<HttpResponseMessage>> refreshTokenMethod);
}