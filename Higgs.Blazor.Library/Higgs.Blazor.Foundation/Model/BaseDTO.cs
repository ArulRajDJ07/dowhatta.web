namespace Higgs.Blazor.Foundation.Model
{
    public class BaseDTO
    {
        public Guid Id { get; set; }

        public int Source { get; set; }

        public string CompanyId { get; set; }

        public Guid? ModifiedBy { get; set; }

        public DateTime? CreatedDt { get; set; }

        public DateTime? ModifiedDt { get; set; }

        public bool? IsDeleted { get; set; } = false;
    }
}
