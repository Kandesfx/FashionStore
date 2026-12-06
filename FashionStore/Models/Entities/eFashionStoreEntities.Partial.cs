using System;
using System.Data.Entity;
using System.Linq;

namespace FashionStore.Models.Entities
{
    public partial class eFashionStoreEntities
    {
        private static readonly string[] AutoDatePropertyNames =
        {
            "CreatedDate",
            "OrderDate",
            "AddedDate",
            "RequestedDate",
            "ReceiptDate",
            "UsedDate"
        };

        public eFashionStoreEntities(string nameOrConnectionString)
            : base(nameOrConnectionString)
        {
            this.Configuration.ProxyCreationEnabled = false;
            this.Configuration.LazyLoadingEnabled = false;
        }

        public override int SaveChanges()
        {
            var now = DateTime.Now;
            foreach (var entry in ChangeTracker.Entries().Where(e => e.State == EntityState.Added))
            {
                foreach (var propName in AutoDatePropertyNames)
                {
                    if (!entry.CurrentValues.PropertyNames.Contains(propName))
                        continue;

                    var propEntry = entry.Property(propName);
                    if (propEntry.CurrentValue is DateTime dt && dt == default(DateTime))
                    {
                        propEntry.CurrentValue = now;
                    }
                }
            }

            return base.SaveChanges();
        }
    }
}
