using System.Windows.Input;

namespace Pulso.App.ViewModels;

/// <summary>
/// Implementación de <see cref="ICommand"/> que adapta acciones asíncronas del
/// ViewModel para poder enlazarlas directamente desde controles XAML.
/// </summary>
/// <remarks>
/// Se encarga de:
/// <list type="bullet">
///   <item>Ejecutar un delegado asíncrono (<c>Func&lt;Task&gt;</c>) capturando excepciones para evitar caídas en <c>async void</c>.</item>
///   <item>Determinar si el comando (y por tanto el botón enlazado) está habilitado mediante <c>canExecute</c>.</item>
///   <item>Notificar a la vista cuando debe reevaluar el estado habilitado mediante <see cref="RaiseCanExecuteChanged"/>.</item>
/// </list>
/// </remarks>
public sealed class RelayCommand : ICommand
{
    private readonly Func<Task> _execute;
    private readonly Func<bool>? _canExecute;
    private readonly Action<Exception>? _onError;

    public RelayCommand(
        Func<Task> execute,
        Func<bool>? canExecute = null,
        Action<Exception>? onError = null)
    {
        _execute = execute;
        _canExecute = canExecute;
        _onError = onError;
    }

    public event EventHandler? CanExecuteChanged;

    public bool CanExecute(object? parameter) => _canExecute?.Invoke() ?? true;
    public async void Execute(object? parameter)
    {
        try
        {
            await _execute();
        }
        catch (Exception exception)
        {
            _onError?.Invoke(exception);
        }
    }
    public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}
