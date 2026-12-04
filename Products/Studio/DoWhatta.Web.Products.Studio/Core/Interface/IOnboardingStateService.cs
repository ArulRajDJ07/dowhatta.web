using DoWhatta.Web.Products.Studio.Core.Entities;

namespace DoWhatta.Web.Products.Studio.Core.Interface
{
    public interface IOnboardingStateService
    {
        OnboardingState State { get; }
        void ToggleFeature(string value);
        void ToggleField(string value);
    }
}
