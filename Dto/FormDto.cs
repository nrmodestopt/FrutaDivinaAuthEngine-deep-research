using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FrutaDivinaAuthEngine.Dto
{
    public class FormDto
    {
        public string FormName { get; set; }

        // Override Equals to check equality based on FormName
        public override bool Equals(object obj)
        {
            if (obj == null || GetType() != obj.GetType())
                return false;

            var other = (FormDto)obj;
            return FormName == other.FormName;
        }

        // Override GetHashCode to match the equality logic (based on FormName)
        public override int GetHashCode()
        {
            return FormName?.GetHashCode() ?? 0;
        }

        // Equality operator
        public static bool operator ==(FormDto left, FormDto right)
        {
            if (ReferenceEquals(left, right)) return true;
            if (ReferenceEquals(left, null)) return false;
            if (ReferenceEquals(right, null)) return false;

            return left.Equals(right);
        }

        // Inequality operator
        public static bool operator !=(FormDto left, FormDto right)
        {
            return !(left == right);
        }
    }
}
