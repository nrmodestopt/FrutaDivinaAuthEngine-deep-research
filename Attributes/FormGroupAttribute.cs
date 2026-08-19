namespace FrutaDivinaAuthEngine.Attributes
{
	[AttributeUsage(AttributeTargets.Class, Inherited = false)]
    public class FormGroupAttribute : Attribute
    {
        public string GroupName { get; }

        public FormGroupAttribute(string groupName)
        {
            GroupName = groupName;
        }
    }
}
