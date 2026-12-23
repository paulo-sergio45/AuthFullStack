using System.ComponentModel.DataAnnotations;

namespace AuthApi.Models
{
    public class AppSettings
    {
        /// <summary>URL do front-end, usada nos links enviados por e-mail.</summary>
        [Required]
        public string FrontendUrl { get; set; } = string.Empty;

        /// <summary>Origens liberadas no CORS (em dev o front usa proxy e nem precisa disso).</summary>
        public string[] CorsOrigins { get; set; } = [];
    }
}
