using System.Collections.Concurrent;
using System.ComponentModel;
using System.Windows.Input;

namespace RsfRbrPowerSteering.ViewModel.Tests;

/// <summary>
/// Creates a <see cref="MainViewModel"/> with recording stubs and executes its <c>async void</c> commands to completion.
/// </summary>
internal sealed class ViewModelFixture
{
    public ViewModelFixture()
    {
        ViewModel = new MainViewModel(CommandManager, MessageService);
    }

    public CommandManagerStub CommandManager { get; } = new();

    public MessageServiceStub MessageService { get; } = new();

    public MainViewModel ViewModel { get; }

    /// <summary>
    /// Executes the command like the WPF dispatcher would and waits until the <c>async void</c> execution completed.
    /// </summary>
    /// <returns>The exceptions the command execution raised to the synchronization context.</returns>
    public static IReadOnlyList<Exception> Execute(ICommand command, object? parameter = null)
        => AsyncVoidSynchronizationContext.Run(() => command.Execute(parameter));

    /// <summary>Writes the standard RSF data and executes the load command, failing the test if loading fails.</summary>
    public static ViewModelFixture CreateLoaded()
    {
        TestRsfData.WriteStandard();
        var fixture = new ViewModelFixture();
        IReadOnlyList<Exception> exceptions = Execute(fixture.ViewModel.Commands.Load);
        Assert.IsEmpty(exceptions);

        return fixture;
    }

    public CarViewModel Car(int id)
        => ViewModel.Cars.Single(car => car.Id == id);

    public static List<string?> RecordPropertyChanges(INotifyPropertyChanged source)
    {
        var propertyNames = new List<string?>();
        source.PropertyChanged += (_, e) => propertyNames.Add(e.PropertyName);

        return propertyNames;
    }

    /// <summary>
    /// Single threaded synchronization context that pumps posted continuations until all <c>async void</c> operations
    /// completed. Exceptions of <c>async void</c> methods are posted to the context and collected instead of crashing the
    /// test host, which mirrors how the WPF dispatcher surfaces them to the application's unhandled exception handler.
    /// </summary>
    private sealed class AsyncVoidSynchronizationContext : SynchronizationContext
    {
        private readonly BlockingCollection<(SendOrPostCallback Callback, object? State)> _queue = [];
        private int _operationCount;

        public static IReadOnlyList<Exception> Run(Action action)
        {
            SynchronizationContext? previousContext = Current;
            var context = new AsyncVoidSynchronizationContext();
            var exceptions = new List<Exception>();
            SetSynchronizationContext(context);

            try
            {
                context.OperationStarted();

                try
                {
                    action();
                }
                finally
                {
                    context.OperationCompleted();
                }

                foreach ((SendOrPostCallback callback, object? state) in context._queue.GetConsumingEnumerable())
                {
                    try
                    {
                        callback(state);
                    }
                    catch (Exception exception)
                    {
                        exceptions.Add(exception);
                    }
                }
            }
            finally
            {
                SetSynchronizationContext(previousContext);
            }

            return exceptions;
        }

        public override void Post(SendOrPostCallback d, object? state)
            => _queue.Add((d, state));

        public override void Send(SendOrPostCallback d, object? state)
            => throw new NotSupportedException();

        public override void OperationStarted()
            => Interlocked.Increment(ref _operationCount);

        public override void OperationCompleted()
        {
            if (Interlocked.Decrement(ref _operationCount) == 0)
            {
                _queue.CompleteAdding();
            }
        }
    }
}
