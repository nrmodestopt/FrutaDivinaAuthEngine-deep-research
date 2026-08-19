using FrutaDivinaAuthEngine.Dto;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FrutaDivinaAuthEngine.Helpers
{
    public class AuthorizedFormManager
    {
        private readonly AuthorizedFormCollection _authorizedForms;

        public AuthorizedFormManager()
        {
            _authorizedForms = new AuthorizedFormCollection();
        }

        public AuthorizedFormCollection GetAuthorizedForms()
        {
            return _authorizedForms;
        }

        public void UpdateAuthorizedForms(IEnumerable<AuthorizedFormDto> updatedForms)
        {
            _authorizedForms.Clear();
            _authorizedForms.AddRange(updatedForms);
        }
    }
}
