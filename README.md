# RocketForms

RocketForms creates website user forms that can be used to gather information and send emails. 

It is used for contact forms or administration forms and has build-in security to reduce risk of hacking attempts.  

## Optional form builder

Module editors can open Form Builder from the module's edit buttons to add, reorder and remove bespoke fields, and choose which fields are required. Dropdown and radio choices are entered one per line. Changes affect future submissions; previously saved submissions retain their field labels and values. Field definitions are part of the module settings and are included in module exports. Existing fields remain optional unless explicitly marked required.

To display the fields, add `@RenderFormFields(Model)` inside the existing form section in the selected AppTheme's `view.cshtml`, within the element posted by the form's existing submit button. The token renders only fields, not a form or submit button. Themes that do not use the token continue to work unchanged. The system `FormFields.cshtml` can be overridden in the AppTheme. The standard `DelayFormButton.cshtml` validates posted fields with jQuery Validation in its Simplisity `s-before` function and stops invalid submissions with `s-stop`. AppThemes that override the button, including PIN-start buttons, must implement equivalent validation in their own `s-before` function. This is client-side validation, not server-side enforcement.

The default admin list and email templates display submission-time labels. An AppTheme that overrides `AdminList.cshtml` or `EmailForm.cshtml` must likewise use `FormField.IsFieldKey`, `FormField.LabelPrefix` and `FormField.IsLabelSnapshot` to display those labels and hide their metadata.

The Form Builder control is registered by the RocketFormsMod module package. Existing installations must install or upgrade that package to register the new control. Submissions continue to use RocketForms' existing file storage, email and optional validation provider. A provider used for the PIN flow must preserve the bespoke field values between `ValidateForm` and `ValidatePin`, just as it does other submitted fields.

