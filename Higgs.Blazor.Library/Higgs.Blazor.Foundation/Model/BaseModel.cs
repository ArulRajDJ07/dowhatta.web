using System;

namespace Higgs.Blazor.Foundation.Model
{
    public class BaseModel : NotifyableType
    {
        public Guid Id { get; set; }
        public DateTime? ModifiedDt { get; set; }
    }
}

