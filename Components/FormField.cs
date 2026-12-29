using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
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

        public static string ExportFields(List<SimplisityInfo> posted)
        {
            var xml = new StringBuilder("<?xml version=\"1.0\" encoding=\"utf-8\"?><rocketformsfields version=\"1\">");
            foreach (var item in posted ?? new List<SimplisityInfo>()) xml.Append(new SimplisityRecord(item).XMLData);
            xml.Append("</rocketformsfields>");
            return xml.ToString();
        }

        public static string ImportFields(List<SimplisityInfo> posted, string xml, out List<SimplisityInfo> importedFields)
        {
            importedFields = posted == null ? new List<SimplisityInfo>() : new List<SimplisityInfo>(posted);
            if (String.IsNullOrWhiteSpace(xml) || Encoding.UTF8.GetByteCount(xml) > 2 * 1024 * 1024) return "RocketForms.builderimportinvalid";

            var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 2 * 1024 * 1024 };
            var document = new XmlDocument { XmlResolver = null };
            try
            {
                using (var reader = XmlReader.Create(new StringReader(xml), settings)) document.Load(reader);
            }
            catch (XmlException)
            {
                return "RocketForms.builderimportinvalid";
            }

            var root = document.DocumentElement;
            if (root == null || root.Name != "rocketformsfields" || root.GetAttribute("version") != "1") return "RocketForms.builderimportinvalid";

            var fieldXmlNodes = root.SelectNodes("./genxml | ./item/genxml");
            if (fieldXmlNodes == null || fieldXmlNodes.Count == 0 || fieldXmlNodes.Count > 100) return "RocketForms.builderimportinvalid";
            foreach (XmlNode child in root.ChildNodes)
            {
                if (child.NodeType == XmlNodeType.Element && child.Name != "genxml" && child.Name != "item") return "RocketForms.builderimportinvalid";
            }

            var additions = new List<SimplisityInfo>();
            foreach (XmlNode node in fieldXmlNodes)
            {
                try
                {
                    var record = new SimplisityRecord { XMLData = node.OuterXml };
                    if (record.XMLDoc == null || record.XMLDoc.DocumentElement == null || record.XMLDoc.DocumentElement.Name != "genxml") return "RocketForms.builderimportinvalid";
                    var field = new FormField(record);
                    var error = ValidateField(field);
                    if (error != "") return error;

                    record.SetXmlProperty("genxml/hidden/key", "");
                    additions.Add(new SimplisityInfo(record));
                }
                catch (FormatException)
                {
                    return "RocketForms.builderimportinvalid";
                }
                catch (OverflowException)
                {
                    return "RocketForms.builderimportinvalid";
                }
            }

            importedFields.AddRange(additions);
            return "";
        }

        private static string ValidateField(FormField field)
        {
            if (field.Name.Trim().Length == 0 || field.Name.Trim().Length > 200) return "RocketForms.builderinvalidlabel";
            if (!Types.Contains(field.ControlType) || field.Width < 1 || field.Width > 12) return "RocketForms.builderinvalidtype";
            if ((field.ControlType == "dropdown" || field.ControlType == "radiobutton") && !field.Choices.Any()) return "RocketForms.buildernochoices";
            return "";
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
                var record = new SimplisityRecord();
                record.SetXmlProperty("genxml/hidden/key", key);
                record.SetXmlProperty("genxml/textbox/name", name);
                record.SetXmlProperty("genxml/select/controltype", type);
                record.SetXmlProperty("genxml/select/width", width.ToString());
                record.SetXmlProperty("genxml/textbox/options", options);
                record.SetXmlProperty("genxml/checkbox/required", item.GetXmlPropertyBool("genxml/checkbox/required").ToString());
                var field = new FormField(record);
                var error = ValidateField(field);
                if (error != "") return error;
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
