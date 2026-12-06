using FashionStore.Models.Entities;

namespace FashionStore.Data
{
    public class ApplicationDbContext : eFashionStoreEntities
    {
        public ApplicationDbContext() : base()
        {
            this.Configuration.ProxyCreationEnabled = false;
            this.Configuration.LazyLoadingEnabled = false;
        }

        public ApplicationDbContext(string nameOrConnectionString) : base(nameOrConnectionString)
        {
            this.Configuration.ProxyCreationEnabled = false;
            this.Configuration.LazyLoadingEnabled = false;
        }
    }
}
