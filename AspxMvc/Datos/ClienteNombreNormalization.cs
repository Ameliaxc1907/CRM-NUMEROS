using System.Data.Entity;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace AspxMvc.Datos
{
    public partial class DB_9AE444_facturacionAvEntities
    {
        public override int SaveChanges()
        {
            NormalizarNombresClientes();
            var cambios = Cliente360ActividadService.CapturarCambios(this);
            int resultado = base.SaveChanges();
            Cliente360ActividadService.RegistrarCambios(this, cambios);
            return resultado;
        }

        public override Task<int> SaveChangesAsync()
        {
            return SaveChangesAsync(CancellationToken.None);
        }

        public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken)
        {
            NormalizarNombresClientes();
            var cambios = Cliente360ActividadService.CapturarCambios(this);
            int resultado = await base.SaveChangesAsync(cancellationToken);
            Cliente360ActividadService.RegistrarCambios(this, cambios);
            return resultado;
        }

        private void NormalizarNombresClientes()
        {
            foreach (var entry in ChangeTracker.Entries<CLIENTES>()
                .Where(a => a.State == EntityState.Added || a.State == EntityState.Modified))
            {
                if (!string.IsNullOrWhiteSpace(entry.Entity.nombreRazonSocial))
                    entry.Entity.nombreRazonSocial = entry.Entity.nombreRazonSocial.Trim().ToUpperInvariant();
            }

        }
    }
}
