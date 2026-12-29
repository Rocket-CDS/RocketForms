using RocketForms.Components;
using System.Collections.Generic;

namespace RocketForms.API
{
    public partial class StartConnect
    {
        private string DisplayBuilder()
        {
            return RenderSystemTemplate("FormBuilder.cshtml");
        }

        private string ExportBuilder()
        {
            var xml = FormField.ExportFields(_postInfo.GetList(FormField.ListName));
            return System.Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(xml));
        }

        private string ImportBuilder()
        {
            List<Simplisity.SimplisityInfo> fields;
            var encodedXml = _postInfo.GetXmlProperty("genxml/hidden/importxml");
            string xml;
            try
            {
                xml = System.Text.Encoding.UTF8.GetString(System.Convert.FromBase64String(encodedXml));
            }
            catch (System.FormatException)
            {
                xml = "";
            }
            var error = FormField.ImportFields(_postInfo.GetList(FormField.ListName), xml, out fields);
            _dataObject.SetSetting("buildererror", error);
            _dataObject.SetSetting("buildersaved", "false");
            if (error == "")
            {
                _dataObject.SetSetting("builderimported", "true");
                _dataObject.SetDataObject("builderposted", fields);
            }
            else
            {
                _dataObject.SetSetting("builderimported", "false");
                _dataObject.SetDataObject("builderposted", _postInfo.GetList(FormField.ListName));
            }
            return DisplayBuilder();
        }

        private string SaveBuilder()
        {
            var error = FormField.SaveFields(_dataObject.ModuleSettings, _postInfo.GetList(FormField.ListName));
            if (error != "")
            {
                _dataObject.SetSetting("buildererror", error);
                _dataObject.SetSetting("buildersaved", "false");
                _dataObject.SetDataObject("builderposted", _postInfo.GetList(FormField.ListName));
            }
            else
            {
                _dataObject.SetSetting("buildererror", "");
                _dataObject.SetSetting("buildersaved", "true");
                _dataObject.SetSetting("builderimported", "false");
            }
            return DisplayBuilder();
        }
    }
}
