using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using Higgs.Blazor.Foundation.Behaviour;

namespace Higgs.Blazor.Foundation.Data
{
    public class Entity : IUpdatable<Entity>
    {
        [Key]
        public Guid Id { get; set; }

        public int Source { get; set; }

        public bool? IsDeleted { get; set; }

        [Required]
        [Column(TypeName = "varchar(4)")]
        public string CompanyId { get; set; }

        public DateTime? ModifiedDt { get; set; }

        public virtual void Update(Entity updatedEntity)
        {
            Source = updatedEntity.Source;
            IsDeleted = updatedEntity.IsDeleted;
            CompanyId = updatedEntity.CompanyId;
            ModifiedDt = updatedEntity.ModifiedDt;
        }
    }
}
