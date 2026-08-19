namespace FrutaDivinaAuthEngine.Helpers
{
	using FrutaDivinaAuthEngine.Attributes;
    using FrutaDivinaAuthEngine.Dto;
    using System;
    using System.Reflection;
    using System.Text;
    using System.Text.Json;

    public class FormGroupHelper
    {
        AuthManager _authManager;

        public FormGroupHelper(AuthManager authManager)
        {
            _authManager = authManager;
        }

        // Method to get the group name based on form name (string)
        public static string? GetFormGroup(Type formType)
        {
            var attribute = (FormGroupAttribute?)Attribute.GetCustomAttribute(formType, typeof(FormGroupAttribute));
            return attribute?.GroupName;
        }

        public Dictionary<string, FormGroupDto> GetFormGroupsByNamespace()
        {
            var formGroups = new Dictionary<string, FormGroupDto>();

            // Get the entry assembly (main executable)
            var entryAssembly = Assembly.GetEntryAssembly();

            if (entryAssembly != null)
            {
                var types = entryAssembly.GetTypes();

                foreach (var type in types)
                {
                    // Check if the class has the FormGroupAttribute
                    var formGroupAttribute = type.GetCustomAttribute<FormGroupAttribute>();

                    if (formGroupAttribute != null)
                    {
                        // Get the namespace (folder) of the class
                        var namespaceName = type.Namespace ?? _authManager.AppName;

                        // Create a FormDto with the UUID from the attribute
                        var formDto = new FormDto
                        {
                            FormName = type.Name
                        };

                        // Add the form to the appropriate namespace group
                        if (!formGroups.ContainsKey(namespaceName))
                        {
                            formGroups.Add(namespaceName, new FormGroupDto());
                        }

                        formGroups[namespaceName].Forms.Add(formDto);
                    }
                }
            }

            return formGroups;
        }
    }
}
