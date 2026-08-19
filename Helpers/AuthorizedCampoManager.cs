using FrutaDivinaAuthEngine.Dto;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FrutaDivinaAuthEngine.Helpers
{
    public class AuthorizedCampoManager
    {
        private readonly AuthorizedCampoCollection _authorizedCampos;

        public AuthorizedCampoManager()
        {
            _authorizedCampos = new AuthorizedCampoCollection();
        }

        public AuthorizedCampoCollection GetAuthorizedCampos()
        {
            return _authorizedCampos;
        }

        public void UpdateAuthorizedCampos(IEnumerable<AuthorizedCampoDto> updatedCampos)
        {
            _authorizedCampos.Clear();
            _authorizedCampos.AddRange(updatedCampos);
        }
    }
}
