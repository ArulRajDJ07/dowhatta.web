using System;

namespace DoWhatta.Web.Products.Studio.Core.Entities
{
    public enum FieldType
    {
        Text = 1,
        Number = 2,
        Date = 3,
        Status = 4,
        Owner = 5,
        Priority = 6
    }

    public class HiggsLoginModel
    {
        public string Email { get; set; } = string.Empty;
        public bool RememberEmail { get; set; }
        public string? ErrorMessage { get; set; }
    }

  
}
