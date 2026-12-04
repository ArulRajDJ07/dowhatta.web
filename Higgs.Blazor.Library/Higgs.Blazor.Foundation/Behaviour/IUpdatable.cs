using Higgs.Blazor.Foundation.Data;

namespace Higgs.Blazor.Foundation.Behaviour
{
    public interface IUpdatable<T> where T : Entity
    {
        void Update(T updatedEntity);
    }
}
