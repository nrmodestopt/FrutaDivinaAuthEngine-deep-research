using Microsoft.Extensions.Configuration;

namespace FrutaDivinaAuthEngine.Config
{
	public class AuthConfiguration
    {
        public string ApiBaseUrl { get; }
		public string ApiDevUrl { get; }
		public string Issuer { get; }
        public string Audience { get; }
        public string PublicKeyResourceName { get; }

        public AuthConfiguration()
        {
            var builder = new ConfigurationBuilder()
                .SetBasePath(AppDomain.CurrentDomain.BaseDirectory)
                .AddJsonFile("apisettings.json", optional: false, reloadOnChange: true);

            IConfiguration config = builder.Build();
            ApiBaseUrl = config["ApiSettings:BaseUrl"];
			ApiDevUrl = config["ApiSettings:DevUrl"];
			Issuer = config["ApiSettings:Issuer"];
            Audience = config["ApiSettings:Audience"];
            PublicKeyResourceName = config["ApiSettings:PublicKey"];
        }
    }
}
