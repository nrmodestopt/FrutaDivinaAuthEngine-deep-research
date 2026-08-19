using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FrutaDivinaAuthEngine.Dto
{
    public class FormDetailsDto
    {
        public string AppName { get; set; }

        public Dictionary<string, FormGroupDto> FromGroups { get; set; }
    }
}
