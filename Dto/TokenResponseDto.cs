using FrutaDivinaAuthEngine.Helpers;
using System;
using System.Collections.Generic;

namespace FrutaDivinaAuthEngine.Dto
{
    public class TokenResponseDto
    {
        public string AccessToken { get; set; }
        public string RefreshToken { get; set; }
        public string RefreshTokenId { get; set; }
        public DateTime AccessTokenExpiry { get; set; }
        public List<AuthorizedFormDto> FormAuthorizations { get; set; } = new List<AuthorizedFormDto>();
        public List<AuthorizedCampoDto> CampoAuthorizations { get; set; } = new List<AuthorizedCampoDto>();
    }
}
