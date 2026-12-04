using System;
namespace Higgs.Blazor.Foundation.Session.Context
{
    public interface IDoWhattaContextService
    {
        bool IsMobile { get; set; }

        DoWhattaContext Current { get; }

        void ClearContext();

        void SetContext(DoWhattaContext context);

        Task InitializeAsync();
    }
}

