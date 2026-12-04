using DoWhatta.Web.Products.Studio.Core.Entities;
using DoWhatta.Web.Products.Studio.Core.Interface;

namespace DoWhatta.Web.Products.Studio.Core.Services
{
    public class OnboardingStateService : IOnboardingStateService
    {
        public OnboardingState State { get; } = new();

        public void ToggleFeature(string value)
        {
            if (State.Features.Contains(value))
                State.Features.Remove(value);
            else
                State.Features.Add(value);
        }

        public void ToggleField(string value)
        {
            if (State.Fields.Contains(value))
                State.Fields.Remove(value);
            else
                State.Fields.Add(value);
        }
    }
}
