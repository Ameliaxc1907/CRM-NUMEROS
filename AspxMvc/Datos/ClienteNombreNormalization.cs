using System.Data.Entity;
using System.Linq;

namespace AspxMvc.Datos
{
    public partial class DB_9AE444_facturacionAvEntities
    {
        public override int SaveChanges()
        {
            foreach (var entry in ChangeTracker.Entries<CLIENTES>()
                .Where(a => a.State == EntityState.Added || a.State == EntityState.Modified))
            {
                if (!string.IsNullOrWhiteSpace(entry.Entity.nombreRazonSocial))
                    entry.Entity.nombreRazonSocial = entry.Entity.nombreRazonSocial.Trim().ToUpperInvariant();
            }

            return base.SaveChanges();
        }
    }
}
