using FrutaDivinaAuthEngine.Dto;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace FrutaDivinaAuthEngine.Helpers
{
    class ClaimManager
    {
        private string _accessToken;

        public ClaimManager(string accessToken)
        {
            _accessToken = accessToken;
        }

        private List<string> GetRoles()
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var jwtToken = tokenHandler.ReadJwtToken(_accessToken);

            var roleClaims = jwtToken.Claims
                .Where(c => c.Type == ClaimTypes.Role)
                .Select(c => c.Value)
                .ToList();

            return roleClaims;
        }

        public string GetFullName()
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var jwtToken = tokenHandler.ReadJwtToken(_accessToken);

            var roleClaims = jwtToken.Claims
                .Where(c => c.Type == "FullName")
                .Select(c => c.Value)
                .FirstOrDefault();

            return roleClaims;
        }

        public string GetEmail()
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var jwtToken = tokenHandler.ReadJwtToken(_accessToken);

            var emailClaims = jwtToken.Claims
                .Where(c => c.Type == ClaimTypes.Email)
                .Select(c => c.Value)
                .FirstOrDefault();

            return emailClaims;
        }

		public string GetUserId()
		{
			var tokenHandler = new JwtSecurityTokenHandler();
			var jwtToken = tokenHandler.ReadJwtToken(_accessToken);

			var userClaims = jwtToken.Claims
				.Where(c => c.Type == ClaimTypes.Sid)
				.Select(c => c.Value)
				.FirstOrDefault();

			return userClaims;
		}

		public bool HasRole(string roleRequested)
        {
            var roles = GetRoles();

            return roles.Any(roles => roles == roleRequested);
        }

        public bool IsAdmin()
        {
            return HasRole("Administrators");
        }

        public bool HasTotalAccess()
        {
            return HasRole("AcessoTotal");
        }
    }
}
