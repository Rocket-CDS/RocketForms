using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using DNNrocketAPI.Components;
using Simplisity;

namespace RocketForms.Components
{
    public class FormField
    {
        public const string ListName = "formbuilderfields";
        public const string LabelPrefix = "formbuilderlabel";
        private static readonly string[] Types = { "textbox", "textarea", "checkbox", "dropdown", "radiobutton" };

        public FormField(SimplisityRecord record)
        {
            Record = record;
        }

        public SimplisityRecord Record { get; private set; }
        public string Key { get { return Record.GetXmlProperty("genxml/hidden/key"); } }
        public string Name { get { return Record.GetXmlProperty("genxml/textbox/name"); } }
        public string ControlType { get { return Record.GetXmlProperty("genxml/select/controltype"); } }
        public int Width { get { return Record.GetXmlPropertyInt("genxml/select/width"); } }
        public string Options { get { return Record.GetXmlProperty("genxml/textbox/options"); } }
        public bool Required { get { return Record.GetXmlPropertyBool("genxml/checkbox/required"); } }
        public IEnumerable<string> Choices { get { return Options.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim()).Where(x => x.Length > 0); } }

        public static List<FormField> GetFields(ModuleFormsLimpet module)
        {
            return module.Record.GetRecordList(ListName).Select(r => new FormField(r)).ToList();
        }

        public static bool IsFieldKey(string key)
        {
            return Regex.IsMatch(key, "^rf[0-9a-f]{32}$");
        }

        public static bool IsLabelSnapshot(string key)
        {
            return key.StartsWith(LabelPrefix, StringComparison.Ordinal) && IsFieldKey(key.Substring(LabelPrefix.Length));
        }

        public static bool IsLabelSnapshot(SimplisityRecord record, string key)
        {
            return IsLabelSnapshot(key) && record.XMLDoc.SelectSingleNode("genxml/" + key.Substring(LabelPrefix.Length)) != null;
        }

        public static string SaveFields(ModuleFormsLimpet module, List<SimplisityInfo> posted)
        {
            var existing = new HashSet<string>(GetFields(module).Select(f => f.Key), StringComparer.Ordinal);
            var keys = new HashSet<string>(StringComparer.Ordinal);
            var fields = new List<SimplisityRecord>();
            foreach (var item in posted)
            {
                var key = item.GetXmlProperty("genxml/hidden/key");
                if (key == "") key = "rf" + Guid.NewGuid().ToString("N");
                else if (!existing.Contains(key) || !IsFieldKey(key)) return "RocketForms.builderinvalidkey";
                if (!keys.Add(key)) return "RocketForms.builderduplicatekey";
                var name = item.GetXmlProperty("genxml/textbox/name").Trim();
                var type = item.GetXmlProperty("genxml/select/controltype");
                var width = item.GetXmlPropertyInt("genxml/select/width");
                var options = item.GetXmlProperty("genxml/textbox/options");
                if (name.Length == 0 || name.Length > 200) return "RocketForms.builderinvalidlabel";
                if (!Types.Contains(type) || width < 1 || width > 12) return "RocketForms.builderinvalidtype";
                var record = new SimplisityRecord();
                record.SetXmlProperty("genxml/hidden/key", key);
                record.SetXmlProperty("genxml/textbox/name", name);
                record.SetXmlProperty("genxml/select/controltype", type);
                record.SetXmlProperty("genxml/select/width", width.ToString());
                record.SetXmlProperty("genxml/textbox/options", options);
                record.SetXmlProperty("genxml/checkbox/required", item.GetXmlPropertyBool("genxml/checkbox/required").ToString());
                var field = new FormField(record);
                if ((type == "dropdown" || type == "radiobutton") && !field.Choices.Any()) return "RocketForms.buildernochoices";
                fields.Add(record);
            }
            module.Record.RemoveRecordList(ListName);
            foreach (var field in fields) module.Record.AddRecordListItem(ListName, field);
            module.Update();
            CacheUtils.ClearAllCache(module.ModuleRef);
            return "";
        }
    }
}
