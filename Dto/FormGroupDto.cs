using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FrutaDivinaAuthEngine.Dto
{
    public class FormGroupDto
    {
        public HashSet<FormDto> Forms { get; set; } = new HashSet<FormDto>();
    }
}
