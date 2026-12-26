using System;
using System.Windows.Input;

namespace SpiceSharpGUI.Windows.Common
{
    public class Command : ICommand
    {
        private Action<object> ExecuteAction { get; }
        private Predicate<object> CanExecutePredicate { get; }

        public event EventHandler CanExecuteChanged
        {
            add { CommandManager.RequerySuggested += value; }
            remove { CommandManager.RequerySuggested -= value; }
        }

        public Command(Action<object> executeAction)
            : this(executeAction, p => true)
        {
        }

        public Command(Action<object> executeAction, Predicate<object> canExecutePredicate)
        {
            ExecuteAction = executeAction;
            CanExecutePredicate = canExecutePredicate;
        }

        public bool CanExecute(object parameter)
        {
            return CanExecutePredicate == null || CanExecutePredicate(parameter);
        }

        public void Execute(object parameter)
        {
            ExecuteAction?.Invoke(parameter);
        }

        public void RaiseCanExecuteChanged()
        {
            CommandManager.InvalidateRequerySuggested();
        }
    }
}
