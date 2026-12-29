# Form validation with Simplisity

This document describes the client-side validation pattern used by RocketForms. Use it when changing a form, adding bespoke fields, or adding a submit action. The important rule is: **run validation from the submit command's `s-before` callback and cancel the command by setting `s-stop="stop"` on that same command element.** Do not add a separate click interceptor or treat native browser submission as the validation flow.

## Request lifecycle

1. A Simplisity action has the `simplisity_click` class and command attributes such as `s-cmd`, `s-post`, `s-return`, and `s-before`.
2. Simplisity binds a click handler to `.simplisity_click` elements. The standard RocketForms button is created dynamically, so `DelayFormButton.cshtml` calls `activateSimplisityPanel()` after inserting it. That call binds the Simplisity events to the posted form and its new button.
3. On click, `simplisity.js` calls the named global function in `s-before` before it sends the API request. It then checks `s-stop` on the clicked command element.
4. If the callback set `s-stop` to `stop`, Simplisity clears the attribute, hides the loader, and does not send the command. Otherwise it sends the request and the controls selected by `s-post`.

The `s-before` callback is invoked without arguments. Keep validation synchronous: Simplisity calls the function and then immediately evaluates `s-stop`.

## RocketForms implementation

The default submit button in `Themes/config-w3/1.0/default/DelayFormButton.cshtml` is rendered with this pattern (Razor substitutes the module-specific id and posted selector):

```html
<div class="simplisity_click"
	 s-before="validateFom42"
	 s-cmd="rocketforms_publicpostform"
	 s-post="#contactform42">
	Send
</div>
```

The callback `validateFom42()` is a global JavaScript function on `window`, so its name can be resolved by Simplisity. The function initializes jQuery Validation for the existing `#Form` form, preserving the existing email rule and error handling. When the posted section includes `.rocketforms-fields`, it validates the named inputs in the `s-post` target as well. If there are errors, it adds `w3-pale-red` and `w3-border-red` to each invalid input; checkbox and radio errors also mark their `.rocketforms-field` wrapper. It then sets `s-stop` on the clicked submit button. This keeps validation and cancellation in Simplisity's command lifecycle.

When no builder fields are present, the callback retains the legacy `form.valid()` path. Do not remove or bypass that path when adjusting bespoke-field validation; forms that do not opt in to builder fields must keep their existing behavior.

`Themes/config-w3/1.0/default/FormFields.cshtml` renders fields inside the caller's existing form/post target. The fields have `name` attributes so jQuery Validation can find and validate them, unique `id` attributes for error styling, and `s-xpath` attributes for Simplisity's posted XML data. A required flag is rendered as the HTML `required` attribute, which jQuery Validation reads; it is not a replacement for the `s-before` callback.

## Pattern for changes

When adding validation to a submit action:

- Put the callback name in that action's `s-before` attribute. For generated buttons, call `activateSimplisityPanel()` after the element is inserted so Simplisity binds its click handler.
- Validate controls belonging to that action's `s-post` target. Avoid a page-wide selector when multiple modules/forms can appear on one page.
- Ensure each control has a `name` (and a unique `id` when it needs an error style). Keep radio controls in one group under the same `name`.
- Use the project's jQuery Validation plugin and preserve rules already configured for the existing form.
- On invalid input, show the project's red state (`w3-pale-red w3-border-red`) and set `s-stop` to `stop` on the command element that has `s-before`.
- Clear previous red classes before validating again, so a corrected field returns to its normal appearance.
- Keep the no-builder/legacy branch intact if the new behavior is conditional on bespoke fields.
- Keep the callback synchronous. Do not rely on throwing an exception, returning `false`, or calling `preventDefault()` to cancel a Simplisity request; cancellation is done with `s-stop`.
- Do not put submission validation in `FormFields.cshtml` as a document click handler. That template renders controls; the action's `s-before` callback owns validation and cancellation.

A minimal shape for a new command callback is:

```javascript
function validateMyForm() {
	var command = $('#mySubmitButton');
	var posted = $(command.attr('s-post'));
	var controls = posted.find(':input[name]');
	var validator = $('#Form').validate();

	controls.removeClass('w3-pale-red w3-border-red');
	if (!controls.valid()) {
		$.each(validator.errorList, function (_, error) {
			var control = $(error.element);
			control.addClass('w3-pale-red w3-border-red');
			if (control.is(':checkbox, :radio')) {
				control.closest('.rocketforms-field').addClass('w3-pale-red w3-border-red');
			}
		});
		command.attr('s-stop', 'stop');
	}
}
```

Use the actual form associated with the posted controls when it is not `#Form`. The sample above illustrates the control flow; follow the existing RocketForms callback when extending its email, builder, or other form-specific rules.

## Important scope and limitations

- `s-post` defines the client-side validation scope as well as what Simplisity posts. Keep required controls inside the same selected container. RocketForms' builder branch validates all named controls in that posted container, not just controls inside `.rocketforms-fields`.
- `s-stop` must be set on the button/element whose command is running. Setting it on a different button will not cancel the current request.
- The standard `DelayFormButton.cshtml` callback is wired to `rocketforms_publicpostform`. A custom AppTheme button or a PIN-start action such as `rocketforms_public1` needs its own `s-before` callback that validates the right posted controls and sets `s-stop` on that action. Do not assume the standard callback automatically validates a custom action.
- This is browser-side validation for UX. It is not server-side enforcement; a server validation provider is needed for rules that must be enforced against crafted requests.
- Simplisity source is in `DNNrocket/Simplisity/js/simplisity.js`. The command-attribute reference is [Simplisity Command Attributes](https://docs.rocket-cds.org/simplisity/CommandAttributes.html).

## Source files

- `Themes/config-w3/1.0/default/DelayFormButton.cshtml` — default submit button, callback and red error styling.
- `Themes/config-w3/1.0/default/FormFields.cshtml` — rendered bespoke controls and required attributes.
- `DNNrocket/Simplisity/js/simplisity.js` — click binding, `s-before` invocation and `s-stop` handling.
- `DNNrocket/js/jquery.validate.min.js` — jQuery Validation plugin used by the default callback.
