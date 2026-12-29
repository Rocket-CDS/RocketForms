using RocketForms.Components;

namespace RocketForms.API
{
    public partial class StartConnect
    {
        private string DisplayBuilder()
        {
            return RenderSystemTemplate("FormBuilder.cshtml");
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
            }
            return DisplayBuilder();
        }
    }
}
