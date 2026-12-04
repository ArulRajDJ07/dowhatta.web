using System.Net;
using Polly;
using Polly.Retry;

namespace Higgs.Blazor.Foundation.Http.policies;

public class ApiRetryPolicy : IApiRetryPolicy
{
    public AsyncRetryPolicy<HttpResponseMessage> GetRetryPolicyWithTokenRefresh(Func<Task> refreshTokenMethod)
    {

        var policy = Policy.HandleResult<HttpResponseMessage>(msg => msg.StatusCode == HttpStatusCode.Unauthorized)
            .RetryAsync(3,
                async (results, retryCount, context) => { await refreshTokenMethod(); });
        return policy;

    }
    public AsyncRetryPolicy<HttpResponseMessage> GetWaitAnRetryPolicy(Func<Task<HttpResponseMessage>> method)
    {
        var policy = Policy.HandleResult<HttpResponseMessage>(msg =>
                msg.StatusCode is HttpStatusCode.TooManyRequests or HttpStatusCode.ServiceUnavailable)
            .WaitAndRetryAsync(3, retryAttempt => TimeSpan.FromSeconds(5));
        return policy;
    }
}