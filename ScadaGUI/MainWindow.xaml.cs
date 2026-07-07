using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Windows.Threading;
using DataConcentrator;
using PLCSimulator;
using ScadaGUI.ViewModel;

namespace ScadaGUI
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    // Code-behind je namerno "prazan" - sva logika je u MainWindowViewModel-u
    // (MVVM pristup), ovde samo postavljamo DataContext i hvatamo Closing event.
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();

            // DataContext je "veza" izmedju XAML-a (View) i ViewModel-a -
            // sve sto pise Binding="{Binding X}" u MainWindow.xaml gleda u ovaj objekat
            DataContext = new MainWindowViewModel();
        }

        // Kada se prozor zatvara, javljamo ViewModel-u da ugasi sve niti i sacuva bazu
        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            (DataContext as MainWindowViewModel)?.OnClosing();
        }
    }
}
