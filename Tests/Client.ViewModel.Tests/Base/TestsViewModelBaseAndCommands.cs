using System;
using System.Threading.Tasks;
using System.Windows.Input;
using NUnit.Framework;
using ViewModel.Base;

namespace Client.ViewModel.Tests.Base
{
    [TestFixture]
    public sealed class TestsViewModelBaseAndCommands
    {
        private const string InitialValue = "initial";
        private const string UpdatedValue = "updated";
        private const string SampleParameter = "payload";

        private const int ZeroCount = 0;
        private const int SingleCallCount = 1;

        private object _capturedParameter;
        private bool _hasExecutedCommand;

        [Test]
        public void IsPropertyUpdated_DifferentValue_ReturnsTrueAndRaisesPropertyChanged()
        {
            SampleViewModel viewModel = new SampleViewModel();
            string changedPropertyName = null;
            viewModel.PropertyChanged += (_, args) => changedPropertyName = args.PropertyName;

            bool hasChanged = viewModel.HasUpdatedLabel(UpdatedValue);

            Assert.That(hasChanged && viewModel.Label == UpdatedValue &&
                changedPropertyName == nameof(SampleViewModel.Label), Is.True);
        }

        [Test]
        public void IsPropertyUpdated_EqualValue_ReturnsFalseWithoutRaisingPropertyChanged()
        {
            SampleViewModel viewModel = new SampleViewModel();
            viewModel.HasUpdatedLabel(InitialValue);
            bool hasRaisedEvent = false;
            viewModel.PropertyChanged += (_, __) => hasRaisedEvent = true;

            bool hasChanged = viewModel.HasUpdatedLabel(InitialValue);

            Assert.That(!hasChanged && !hasRaisedEvent, Is.True);
        }

        [Test]
        public void NotifyAllCommandsCanExecuteChanged_WithNotifyingCommands_RaisesEventOnAllCommands()
        {
            SampleViewModel viewModel = new SampleViewModel();
            int firstCount = ZeroCount;
            int secondCount = ZeroCount;
            viewModel.PrimaryCommand.CanExecuteChanged += (_, __) => firstCount++;
            viewModel.SecondaryCommand.CanExecuteChanged += (_, __) => secondCount++;

            viewModel.RefreshAllCommands();

            Assert.That(firstCount == SingleCallCount && secondCount == SingleCallCount, Is.True);
        }

        [Test]
        public void NotifyCommandCanExecuteChanged_NotifyingCommand_RaisesCanExecuteChanged()
        {
            SampleViewModel viewModel = new SampleViewModel();
            int raisedCount = ZeroCount;
            viewModel.PrimaryCommand.CanExecuteChanged += (_, __) => raisedCount++;

            viewModel.RefreshSingleCommand(viewModel.PrimaryCommand);

            Assert.That(raisedCount, Is.EqualTo(SingleCallCount));
        }

        [Test]
        public void NotifyCommandCanExecuteChanged_NullCommand_DoesNotThrow()
        {
            SampleViewModel viewModel = new SampleViewModel();

            TestDelegate notifyNull = () => viewModel.RefreshSingleCommand(null);

            Assert.That(notifyNull, Throws.Nothing);
        }

        [Test]
        public void CanExecute_RelayCommandWithoutPredicate_ReturnsTrue()
        {
            RelayCommand command = new RelayCommand(() => { });

            bool canExecute = command.CanExecute(null);

            Assert.That(canExecute, Is.True);
        }

        [Test]
        public void CanExecute_RelayCommandWithPredicate_ReturnsPredicateResult()
        {
            RelayCommand command = new RelayCommand(_ => { }, parameter => Equals(parameter, SampleParameter));

            bool canExecute = command.CanExecute(UpdatedValue);

            Assert.That(canExecute, Is.False);
        }

        [Test]
        public void Execute_RelayCommandParameterized_ForwardsParameterToAction()
        {
            object capturedParameter = null;
            RelayCommand command = new RelayCommand(parameter => capturedParameter = parameter);

            command.Execute(SampleParameter);

            Assert.That(capturedParameter, Is.EqualTo(SampleParameter));
        }

        [Test]
        public void Execute_RelayCommandParameterless_InvokesAction()
        {
            int executionCount = ZeroCount;
            RelayCommand command = new RelayCommand(() => executionCount++);

            command.Execute(null);

            Assert.That(executionCount, Is.EqualTo(SingleCallCount));
        }

        [Test]
        public void RaiseCanExecuteChanged_RelayCommand_RaisesEvent()
        {
            RelayCommand command = new RelayCommand(() => { });
            bool hasRaised = false;
            command.CanExecuteChanged += (_, __) => hasRaised = true;

            command.RaiseCanExecuteChanged();

            Assert.That(hasRaised, Is.True);
        }

        [Test]
        public void CanExecute_AsyncRelayCommandWhileRunning_ReturnsFalseUntilCompleted()
        {
            TaskCompletionSource<bool> gate = new TaskCompletionSource<bool>();
            AsyncRelayCommand command = new AsyncRelayCommand(() => gate.Task);

            command.Execute(null);
            bool canExecuteWhileRunning = command.CanExecute(null);
            gate.SetResult(true);

            Assert.That(!canExecuteWhileRunning && command.CanExecute(null), Is.True);
        }

        [Test]
        public void CanExecute_AsyncRelayCommandWithParameterPredicate_EvaluatesPredicate()
        {
            AsyncRelayCommand command = new AsyncRelayCommand(_ => Task.CompletedTask,
                parameter => Equals(parameter, SampleParameter));

            bool canExecuteMatching = command.CanExecute(SampleParameter);

            Assert.That(canExecuteMatching && !command.CanExecute(UpdatedValue), Is.True);
        }

        [Test]
        public void Execute_AsyncRelayCommandParameterized_ForwardsParameterAndRestoresCanExecute()
        {
            _capturedParameter = null;
            _hasExecutedCommand = false;
            AsyncRelayCommand command = new AsyncRelayCommand(CaptureParameterAsync);

            command.Execute(SampleParameter);

            Assert.That(_hasExecutedCommand && Equals(_capturedParameter, SampleParameter) &&
                command.CanExecute(SampleParameter), Is.True);
        }

        private Task CaptureParameterAsync(object parameter)
        {
            _capturedParameter = parameter;
            _hasExecutedCommand = true;
            return Task.CompletedTask;
        }

        private sealed class SampleViewModel : ViewModelBase
        {
            private string _label;

            public SampleViewModel()
            {
                PrimaryCommand = new RelayCommand(() => { });
                SecondaryCommand = new AsyncRelayCommand(() => Task.CompletedTask);
            }

            public string Label => _label;

            public ICommand PrimaryCommand { get; }

            public ICommand SecondaryCommand { get; }

            public bool HasUpdatedLabel(string newValue)
            {
                return IsPropertyUpdated(ref _label, newValue, nameof(Label));
            }

            public void RefreshAllCommands()
            {
                NotifyAllCommandsCanExecuteChanged();
            }

            public void RefreshSingleCommand(ICommand command)
            {
                NotifyCommandCanExecuteChanged(command);
            }
        }
    }
}
