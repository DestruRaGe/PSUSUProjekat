using System;
using System.Windows.Input;

namespace ScadaGUI.ViewModel
{
    // Standardna implementacija ICommand-a koja se koristi u MVVM patternu -
    // umesto da u XAML-u pisemo Click="Dugme_Click" pa u code-behind-u rucno
    // radimo logiku, ovde komandu vezujemo direktno u ViewModel preko Command="{Binding ...}".
    public class RelayCommand : ICommand
    {
        // metoda koja se izvrsava kada se komanda pozove (npr klik na dugme)
        private readonly Action<object> execute;

        // opciona provera da li dugme uopste sme da se klikne (ako je null, uvek moze)
        private readonly Predicate<object> canExecute;

        public RelayCommand(Action<object> execute, Predicate<object> canExecute = null)
        {
            this.execute = execute;
            this.canExecute = canExecute;
        }

        // WPF sam prati kada treba ponovo da proveri CanExecute (npr posle svakog klika
        // ili promene fokusa) preko CommandManager.RequerySuggested
        public event EventHandler CanExecuteChanged
        {
            add { CommandManager.RequerySuggested += value; }
            remove { CommandManager.RequerySuggested -= value; }
        }

        public bool CanExecute(object parameter) => canExecute == null || canExecute(parameter);

        public void Execute(object parameter) => execute(parameter);
    }
}
