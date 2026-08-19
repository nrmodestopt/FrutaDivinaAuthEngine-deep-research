using System;
using System.Collections.Generic;
using System.Linq;

namespace FrutaDivinaAuthEngine.Dto
{
    public class AuditEntryDto
    {
        public string AppName { get; set; }  // The name of the application
        public string FormName { get; set; }  // The form where changes are made

        // A list of audit entries for different tables and actions
        public List<AuditTableEntry> AuditEntries { get; set; } = new List<AuditTableEntry>();

        // Add Old Values for modifications or deletions
        public void AddOldValue(string propertyName, object value, string tableName, string actionType, string recordId)
        {
            var entry = GetOrCreateAuditEntry(tableName, actionType, recordId);
            entry.OldValues[propertyName] = new PropertyChange { Value = value };
        }

        // Add New Values for additions or modifications
        public void AddNewValue(string propertyName, object value, string tableName, string actionType, string recordId)
        {
            var entry = GetOrCreateAuditEntry(tableName, actionType, recordId);
            entry.NewValues[propertyName] = new PropertyChange { Value = value };
        }

        // Add New Values for additions or modifications
        public void EditRecordPrimaryKey(string tableName, string actionType, string recordId, string newRecordId)
        {
            var entry = GetOrCreateAuditEntry(tableName, actionType, recordId);
            entry.RecordId = newRecordId;  // Update the RecordId for the relevant entry
        }

        // Edit the RecordId of an existing audit entry
        public void EditRecordId(string propertyName, string newRecordId)
        {
            foreach (var entry in AuditEntries)
            {
                if (entry.NewValues.ContainsKey(propertyName) && entry.ActionType == "Added")
                {
                    entry.RecordId = newRecordId;  // Update the RecordId for the relevant entry
                }
            }
        }

        // Get or create a new audit entry
        private AuditTableEntry GetOrCreateAuditEntry(string tableName, string actionType, string recordId)
        {
            var entry = AuditEntries.FirstOrDefault(e => e.TableName == tableName && e.ActionType == actionType && e.RecordId == recordId);
            if (entry == null)
            {
                entry = new AuditTableEntry
                {
                    TableName = tableName,
                    ActionType = actionType,
                    RecordId = recordId
                };
                AuditEntries.Add(entry);
            }
            return entry;
        }
    }

    // Represents a single audit entry for a table
    public class AuditTableEntry
    {
        public string TableName { get; set; }  // The name of the table
        public string ActionType { get; set; }  // Add, Update, or Delete
        public string RecordId { get; set; }    // The record ID being modified

        // Old values for this table entry
        public Dictionary<string, PropertyChange> OldValues { get; set; } = new Dictionary<string, PropertyChange>();

        // New values for this table entry
        public Dictionary<string, PropertyChange> NewValues { get; set; } = new Dictionary<string, PropertyChange>();
    }

    // Represents a property change
    public class PropertyChange
    {
        public object Value { get; set; }  // The value of the property
    }
}
