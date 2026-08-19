using System.Collections.ObjectModel;

namespace FrutaDivinaAuthEngine.Dto
{
    public class AuthorizedFormDto
    {
        public string ApplicationName { get; set; }
        public string FormName { get; set; } // The name of the form (from AE_Formularios)
        public string FormUUID { get; set; }
        public bool AcessoAutorizado { get; set; }
        public bool PermissaoEscrita { get; set; }
    }

    public class AuthorizedFormCollection : Collection<AuthorizedFormDto>
    {
        // Override Add method to provide custom logic if needed
        public new void Add(AuthorizedFormDto item)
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
        public void AddRange(IEnumerable<AuthorizedFormDto> items)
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

        // Custom FirstOrDefault implementation
        public AuthorizedFormDto FirstOrDefault(Func<AuthorizedFormDto, bool> predicate)
        {
            foreach (var form in this)
            {
                if (predicate(form))
                {
                    return form;
                }
            }
            return null; // Return null if no match is found, consistent with LINQ FirstOrDefault
        }

        // Custom methods for collection-specific behavior
        public AuthorizedFormDto GetByFormUUID(string formUUID)
        {
            foreach (var form in this)
            {
                if (form.FormUUID == formUUID)
                {
                    return form;
                }
            }
            throw new InvalidOperationException("Form with specified ID not found.");
        }
    }
}
