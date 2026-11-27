using FluentValidation;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using System.Reflection;

namespace UI.Client.Components.Validation;

/// <summary>
/// Conecta FluentValidation con EditForm y permite mostrar errores de validación devueltos por la API.
/// </summary>
public sealed class FluentValidator : ComponentBase, IDisposable
{
    private ValidationMessageStore? _messageStore;

    [CascadingParameter]
    private EditContext? CurrentEditContext { get; set; }

    [Inject]
    private IServiceProvider ServiceProvider { get; set; } = default!;

    protected override void OnInitialized()
    {
        if (CurrentEditContext is null)
        {
            throw new InvalidOperationException(
                $"{nameof(FluentValidator)} requiere un parámetro en cascada de tipo {nameof(EditContext)} (dentro de EditForm).");
        }

        _messageStore = new ValidationMessageStore(CurrentEditContext);
        CurrentEditContext.OnValidationRequested += HandleValidationRequested;
        CurrentEditContext.OnFieldChanged += HandleFieldChanged;
    }

    public void DisplayServerErrors(IReadOnlyDictionary<string, string[]> errors)
    {
        if (CurrentEditContext is null || _messageStore is null)
        {
            return;
        }

        _messageStore.Clear();

        var model = CurrentEditContext.Model;
        var properties = model.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance);

        foreach (var (field, messages) in errors)
        {
            var matchedProperty = properties.FirstOrDefault(p =>
                string.Equals(p.Name, field, StringComparison.OrdinalIgnoreCase));

            var fieldIdentifier = matchedProperty is not null
                ? new FieldIdentifier(model, matchedProperty.Name)
                : new FieldIdentifier(model, field);

            _messageStore.Add(fieldIdentifier, messages);
        }

        CurrentEditContext.NotifyValidationStateChanged();
    }

    private void HandleValidationRequested(object? sender, ValidationRequestedEventArgs args)
    {
        if (CurrentEditContext is null || _messageStore is null)
        {
            return;
        }

        _messageStore.Clear();

        var validator = ResolveValidator(CurrentEditContext.Model.GetType());
        if (validator is null)
        {
            CurrentEditContext.NotifyValidationStateChanged();
            return;
        }

        var context = new ValidationContext<object>(CurrentEditContext.Model);
        var result = validator.Validate(context);

        foreach (var failure in result.Errors)
        {
            var fieldIdentifier = new FieldIdentifier(CurrentEditContext.Model, failure.PropertyName);
            _messageStore.Add(fieldIdentifier, failure.ErrorMessage);
        }

        CurrentEditContext.NotifyValidationStateChanged();
    }

    private void HandleFieldChanged(object? sender, FieldChangedEventArgs args)
    {
        if (CurrentEditContext is null || _messageStore is null)
        {
            return;
        }

        _messageStore.Clear(args.FieldIdentifier);

        var validator = ResolveValidator(CurrentEditContext.Model.GetType());
        if (validator is null)
        {
            CurrentEditContext.NotifyValidationStateChanged();
            return;
        }

        var context = new ValidationContext<object>(CurrentEditContext.Model);
        var result = validator.Validate(context);

        foreach (var failure in result.Errors.Where(e =>
            string.Equals(e.PropertyName, args.FieldIdentifier.FieldName, StringComparison.OrdinalIgnoreCase)))
        {
            _messageStore.Add(args.FieldIdentifier, failure.ErrorMessage);
        }

        CurrentEditContext.NotifyValidationStateChanged();
    }

    private IValidator? ResolveValidator(Type modelType)
    {
        var validatorType = typeof(IValidator<>).MakeGenericType(modelType);
        return ServiceProvider.GetService(validatorType) as IValidator;
    }

    public void Dispose()
    {
        if (CurrentEditContext is not null)
        {
            CurrentEditContext.OnValidationRequested -= HandleValidationRequested;
            CurrentEditContext.OnFieldChanged -= HandleFieldChanged;
        }
    }
}
