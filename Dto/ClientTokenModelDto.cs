using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FrutaDivinaAuthEngine.Dto
{
    public class ClientTokenModelDto
    {
        public string AccessToken { get; set; }
        public string Hwid { get; set; } // Include HWID
    }

    public class ClientTokenModelRefreshDto : ClientTokenModelDto
    {
        public string RefreshToken { get; set; }
        public string RefreshTokenId { get; set; }
    }
}
