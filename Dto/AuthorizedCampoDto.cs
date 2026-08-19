using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FrutaDivinaAuthEngine.Dto
{
    public class AuthorizedCampoDto
    {
        public int CamposId { get; set; }

        public string CampoName { get; set; }

        public bool Authorized { get; set; }
    }

    public class AuthorizedCampoCollection : Collection<AuthorizedCampoDto>
    {
        // Override Add method to provide custom logic if needed
        public new void Add(AuthorizedCampoDto item)
        {
            // You can add validation logic here before adding
            if (item == null)
            {
                throw new ArgumentNullException(nameof(item), "Cannot add a null item to the collection.");
            }

            // Call the base Add method to actually add the item
            base.Add(item);
        }

        // AddRange method to add multiple items at once
        public void AddRange(IEnumerable<AuthorizedCampoDto> items)
        {
            if (items == null)
            {
                throw new ArgumentNullException(nameof(items), "Cannot add a null collection.");
            }

            foreach (var item in items)
            {
                Add(item); // Use the overridden Add method
            }
        }

        // Custom methods for collection-specific behavior
        public AuthorizedCampoDto GetByCamposId(int camposId)
        {
            foreach (var campo in this)
            {
                if (campo.CamposId == camposId)
                {
                    return campo;
                }
            }
            throw new InvalidOperationException("Campo with specified ID not found.");
        }

        public bool ContainsCamposId(int camposId)
        {
            foreach (var campo in this)
            {
                if (campo.CamposId == camposId)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
